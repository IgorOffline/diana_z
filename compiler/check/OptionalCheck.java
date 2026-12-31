package compiler.check;

import com.sun.source.tree.BinaryTree;
import com.sun.source.tree.CompilationUnitTree;
import com.sun.source.tree.CompoundAssignmentTree;
import com.sun.source.tree.ExpressionTree;
import com.sun.source.tree.InstanceOfTree;
import com.sun.source.tree.LiteralTree;
import com.sun.source.tree.MemberSelectTree;
import com.sun.source.tree.MethodInvocationTree;
import com.sun.source.tree.Tree;
import com.sun.source.util.JavacTask;
import com.sun.source.util.Plugin;
import com.sun.source.util.TaskEvent;
import com.sun.source.util.TaskListener;
import com.sun.source.util.TreePath;
import com.sun.source.util.TreePathScanner;
import com.sun.source.util.Trees;
import java.util.List;
import java.util.Optional;
import javax.lang.model.element.Element;
import javax.lang.model.element.ElementKind;
import javax.lang.model.element.ExecutableElement;
import javax.lang.model.element.TypeElement;
import javax.lang.model.element.VariableElement;
import javax.lang.model.type.ArrayType;
import javax.lang.model.type.DeclaredType;
import javax.lang.model.type.TypeKind;
import javax.lang.model.type.TypeMirror;
import javax.tools.Diagnostic;

/**
 * A javac plugin that turns uses of Optional which compile, but are almost surely wrong, into
 * errors. It knows the type of each expression, which a search through the text cannot: "x" + name
 * is fine for a String, and writes Optional[...] for an Optional.
 *
 * <p>It uses only javac's public API, so a new JDK does not break it. javac finds it through
 * META-INF/services/com.sun.source.util.Plugin on its -processorpath, and runs it with
 * -Xplugin:OptionalCheck; OptionalTest.cs in test/test_silver_beginner does both.
 */
public final class OptionalCheck implements Plugin {
  public String getName() {
    return "OptionalCheck";
  }

  public void init(final JavacTask task, String... arguments) {
    final Trees trees = Trees.instance(task);
    task.addTaskListener(
        new TaskListener() {
          public void finished(TaskEvent event) {
            // Once a class is analyzed, each of its expressions has its type; a file with two
            // classes is analyzed twice, so only the class of the event is looked through
            if (event.getKind() != TaskEvent.Kind.ANALYZE) return;
            CompilationUnitTree unit = event.getCompilationUnit();
            Optional<TreePath> type = Optional.ofNullable(trees.getPath(event.getTypeElement()));
            if (type.isPresent()) new Scan(trees).scan(type.get(), unit);
          }
        });
  }

  /**
   * Looks through one file and reports each mistake as a compile error; each visit gets the file,
   * which the report needs
   */
  private static final class Scan extends TreePathScanner<Void, CompilationUnitTree> {
    private final Trees trees;

    Scan(Trees trees) {
      this.trees = trees;
    }

    public Void visitBinary(BinaryTree tree, CompilationUnitTree unit) {
      boolean isLeft = isOptional(tree.getLeftOperand());
      boolean isRight = isOptional(tree.getRightOperand());
      Tree.Kind kind = tree.getKind();
      // An Optional cannot be added to a number, so a + with one always makes text
      if (kind == Tree.Kind.PLUS && (isLeft || isRight)) {
        report(
            unit, tree, "an Optional is written into text as Optional[...]; use get() or orElse");
      }
      boolean isComparison = kind == Tree.Kind.EQUAL_TO || kind == Tree.Kind.NOT_EQUAL_TO;
      if (isComparison && (isLeft || isRight)) {
        report(unit, tree, "== and != on an Optional compare the boxes, not what is in them");
      }
      return super.visitBinary(tree, unit);
    }

    public Void visitCompoundAssignment(CompoundAssignmentTree tree, CompilationUnitTree unit) {
      if (tree.getKind() == Tree.Kind.PLUS_ASSIGNMENT && isOptional(tree.getExpression())) {
        report(
            unit, tree, "an Optional is written into text as Optional[...]; use get() or orElse");
      }
      return super.visitCompoundAssignment(tree, unit);
    }

    public Void visitInstanceOf(InstanceOfTree tree, CompilationUnitTree unit) {
      if (isOptional(tree.getExpression())) {
        report(unit, tree, "instanceof on an Optional tests the box, not what is in it");
      }
      return super.visitInstanceOf(tree, unit);
    }

    public Void visitLiteral(LiteralTree tree, CompilationUnitTree unit) {
      if (tree.getKind() == Tree.Kind.NULL_LITERAL) {
        report(unit, tree, "a raw null; use an Optional");
      }
      return super.visitLiteral(tree, unit);
    }

    public Void visitMethodInvocation(MethodInvocationTree tree, CompilationUnitTree unit) {
      Optional<Element> found = element(getCurrentPath());
      if (found.isPresent() && found.get() instanceof ExecutableElement) {
        ExecutableElement method = (ExecutableElement) found.get();
        checkArguments(tree, method, unit);
        checkEquals(tree, method, unit);
        checkOptionalOf(tree, method, unit);
      }
      return super.visitMethodInvocation(tree, unit);
    }

    // An Optional given where any Object is taken, as in map.get(name) or list.contains(name),
    // looks for the box and so never finds what is in it
    private void checkArguments(
        MethodInvocationTree tree, ExecutableElement method, CompilationUnitTree unit) {
      String owner = ownerName(method);
      // x.equals(y) has a check of its own, just below; Objects.equals(x, y) is checked here
      boolean isEquals =
          method.getSimpleName().contentEquals("equals") && tree.getArguments().size() == 1;
      if (owner.equals("java.util.Optional") || isEquals) return;
      List<? extends VariableElement> parameters = method.getParameters();
      List<? extends ExpressionTree> arguments = tree.getArguments();
      for (int i = 0; i < arguments.size() && !parameters.isEmpty(); i++) {
        if (!isOptional(arguments.get(i))) continue;
        int last = parameters.size() - 1;
        TypeMirror parameter = parameters.get(Math.min(i, last)).asType();
        if (method.isVarArgs() && i >= last && parameter.getKind() == TypeKind.ARRAY) {
          parameter = ((ArrayType) parameter).getComponentType();
        }
        if (isNamed(parameter, "java.lang.Object") || owner.equals("java.util.Objects")) {
          report(
              unit,
              tree,
              "an Optional given to "
                  + owner
                  + "."
                  + method.getSimpleName()
                  + ", which takes any Object; give it what is in the Optional");
        }
      }
    }

    // name.equals("x") is always false when name is an Optional, and so is the other way around
    private void checkEquals(
        MethodInvocationTree tree, ExecutableElement method, CompilationUnitTree unit) {
      boolean isEquals = method.getSimpleName().contentEquals("equals");
      Tree select = tree.getMethodSelect();
      if (!isEquals || tree.getArguments().size() != 1) return;
      if (select.getKind() != Tree.Kind.MEMBER_SELECT) return;
      boolean isReceiver = isOptional(((MemberSelectTree) select).getExpression());
      boolean isArgument = isOptional(tree.getArguments().get(0));
      if (isReceiver != isArgument) {
        report(unit, tree, "equals between an Optional and a value is always false");
      }
    }

    // Optional.of throws on a missing value: a part of the parse tree may be left out, and a map
    // may not have the key, so those take Optional.ofNullable (or containsKey first)
    private void checkOptionalOf(
        MethodInvocationTree tree, ExecutableElement method, CompilationUnitTree unit) {
      boolean isOf = method.getSimpleName().contentEquals("of");
      if (!ownerName(method).equals("java.util.Optional") || !isOf) return;
      if (tree.getArguments().size() != 1) return;
      Optional<Element> found = element(new TreePath(getCurrentPath(), tree.getArguments().get(0)));
      if (!found.isPresent()) return;
      Element inner = found.get();
      String owner = ownerName(inner);
      boolean isPart =
          inner.getKind() == ElementKind.FIELD
              || (inner instanceof ExecutableElement
                  && ((ExecutableElement) inner).getParameters().isEmpty());
      if (owner.contains("Parser.") && isPart) {
        report(unit, tree, "Optional.of on a part of the parse tree, which may be left out");
      }
      if (isMap(owner)) {
        report(unit, tree, "Optional.of on a map lookup, which may find nothing");
      }
    }

    private boolean isOptional(Tree tree) {
      Optional<TypeMirror> type =
          Optional.ofNullable(trees.getTypeMirror(new TreePath(getCurrentPath(), tree)));
      return type.isPresent() && isNamed(type.get(), "java.util.Optional");
    }

    private Optional<Element> element(TreePath path) {
      return Optional.ofNullable(trees.getElement(path));
    }

    private void report(CompilationUnitTree unit, Tree tree, String message) {
      trees.printMessage(Diagnostic.Kind.ERROR, message, tree, unit);
    }
  }

  private static boolean isNamed(TypeMirror type, String name) {
    if (type.getKind() != TypeKind.DECLARED) return false;
    Element element = ((DeclaredType) type).asElement();
    return ((TypeElement) element).getQualifiedName().contentEquals(name);
  }

  // The class the element is in, such as java.util.Map for get
  private static String ownerName(Element element) {
    Element owner = element.getEnclosingElement();
    if (!(owner instanceof TypeElement)) return "";
    return ((TypeElement) owner).getQualifiedName().toString();
  }

  private static boolean isMap(String owner) {
    String[] maps = {
      "java.util.Map",
      "java.util.HashMap",
      "java.util.LinkedHashMap",
      "java.util.TreeMap",
      "java.util.SortedMap",
      "java.util.NavigableMap"
    };
    for (String map : maps) {
      if (owner.equals(map)) return true;
    }
    return false;
  }
}
