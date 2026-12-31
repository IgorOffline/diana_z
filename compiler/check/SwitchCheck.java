package compiler.check;

import com.sun.source.tree.BlockTree;
import com.sun.source.tree.BreakTree;
import com.sun.source.tree.CaseTree;
import com.sun.source.tree.CompilationUnitTree;
import com.sun.source.tree.ContinueTree;
import com.sun.source.tree.StatementTree;
import com.sun.source.tree.SwitchExpressionTree;
import com.sun.source.tree.SwitchTree;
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
import javax.tools.Diagnostic;

/**
 * A javac plugin that keeps each switch in a function of its own: the switch is the whole body of
 * the function, with nothing before or after it, and each case ends with return or throw, never
 * with break, continue, or by falling into the next case.
 *
 * <p>Like OptionalCheck, it uses only javac's public API. javac finds it through
 * META-INF/services/com.sun.source.util.Plugin on its -processorpath, and runs it with
 * -Xplugin:SwitchCheck; SwitchTest.cs in test/test_silver_beginner does both.
 */
public final class SwitchCheck implements Plugin {
  public String getName() {
    return "SwitchCheck";
  }

  public void init(final JavacTask task, String... arguments) {
    final Trees trees = Trees.instance(task);
    task.addTaskListener(
        new TaskListener() {
          public void finished(TaskEvent event) {
            // A file with two classes is analyzed twice, so only the class of the event is looked
            // through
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

    public Void visitSwitch(SwitchTree tree, CompilationUnitTree unit) {
      if (!isWholeFunction(getCurrentPath())) {
        report(
            unit,
            tree,
            "a switch is the whole of its function, with nothing before or after it: move it"
                + " into a function of its own");
      }
      checkCases(tree.getCases(), unit);
      return super.visitSwitch(tree, unit);
    }

    public Void visitSwitchExpression(SwitchExpressionTree tree, CompilationUnitTree unit) {
      report(
          unit,
          tree,
          "a switch is a statement that is the whole of its function, with a return in each case");
      return super.visitSwitchExpression(tree, unit);
    }

    public Void visitBreak(BreakTree tree, CompilationUnitTree unit) {
      if (isInSwitch(getCurrentPath())) {
        report(unit, tree, "a case ends with return or throw, not break");
      }
      return super.visitBreak(tree, unit);
    }

    public Void visitContinue(ContinueTree tree, CompilationUnitTree unit) {
      if (isInSwitch(getCurrentPath())) {
        report(unit, tree, "a case ends with return or throw, not continue");
      }
      return super.visitContinue(tree, unit);
    }

    // Each case ends with return or throw; a case with nothing in it shares the next one's end,
    // as in case 1: case 2: return true;
    private void checkCases(List<? extends CaseTree> cases, CompilationUnitTree unit) {
      for (int i = 0; i < cases.size(); i++) {
        CaseTree one = cases.get(i);
        if (one.getCaseKind() == CaseTree.CaseKind.RULE) {
          report(unit, one, "a case is written case X: with a return, not case X ->");
          continue;
        }
        List<? extends StatementTree> statements = one.getStatements();
        boolean isLast = i == cases.size() - 1;
        if (statements.isEmpty() && !isLast) continue;
        // A break or continue at the end has an error of its own
        if (statements.isEmpty() || !isEnd(statements.get(statements.size() - 1))) {
          report(unit, one, "a case ends with return or throw");
        }
      }
    }

    private void report(CompilationUnitTree unit, Tree tree, String message) {
      trees.printMessage(Diagnostic.Kind.ERROR, message, tree, unit);
    }
  }

  private static boolean isEnd(StatementTree statement) {
    Tree.Kind kind = statement.getKind();
    return kind == Tree.Kind.RETURN
        || kind == Tree.Kind.THROW
        || kind == Tree.Kind.BREAK
        || kind == Tree.Kind.CONTINUE;
  }

  // The switch is the only statement of the block that is the body of a method
  private static boolean isWholeFunction(TreePath path) {
    TreePath block = path.getParentPath();
    if (block.getLeaf().getKind() != Tree.Kind.BLOCK) return false;
    if (block.getParentPath().getLeaf().getKind() != Tree.Kind.METHOD) return false;
    return ((BlockTree) block.getLeaf()).getStatements().size() == 1;
  }

  /**
   * Whether the break or continue leaves a switch: the nearest switch or loop around it is a
   * switch. A break in a loop in a case leaves only the loop, which is fine.
   */
  private static boolean isInSwitch(TreePath path) {
    TreePath at = path.getParentPath();
    while (true) {
      Tree.Kind kind = at.getLeaf().getKind();
      if (kind == Tree.Kind.SWITCH || kind == Tree.Kind.SWITCH_EXPRESSION) return true;
      // A break or continue cannot leave a loop's method or class either
      if (isLoop(kind) || kind == Tree.Kind.METHOD || kind == Tree.Kind.CLASS) return false;
      at = at.getParentPath();
    }
  }

  private static boolean isLoop(Tree.Kind kind) {
    return kind == Tree.Kind.FOR_LOOP
        || kind == Tree.Kind.ENHANCED_FOR_LOOP
        || kind == Tree.Kind.WHILE_LOOP
        || kind == Tree.Kind.DO_WHILE_LOOP;
  }
}
