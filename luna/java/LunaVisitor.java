package luna;

import compiler.CompileError;
import compiler.RustName;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.TreeSet;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.Trees;

/**
 * Emits Rust source from a Luna parse tree: one function per music block or score, read and checked
 * by MusicReader, then written by RustMusic
 */
public class LunaVisitor extends LunaParserBaseVisitor<Void> {

  /** Music builds diana_music values, so it only makes sense inside a crate: --module */
  private final boolean module;

  private final StringBuilder out = new StringBuilder();

  /** The scores by their names, as they are in the table at the top of the Rust */
  private final StringBuilder scores = new StringBuilder();

  /** diana_music names the music uses, imported at the top of the file */
  private final Set<String> imports = new TreeSet<String>();

  private final MusicTable music = new MusicTable();

  /** The names of those that a score or other music uses */
  private final Set<String> used = new HashSet<String>();

  public LunaVisitor(boolean module) {
    this.module = module;
  }

  @Override
  public Void visitFile(LunaParser.FileContext ctx) {
    if (!module) {
      throw CompileError.at(
          ctx, "a .luna file needs --module: its music builds diana_music values");
    }
    Map<String, Integer> defined = new HashMap<String, Integer>();
    for (ParseTree child : ctx.children) {
      if (child instanceof LunaParser.StoredShapeContext) {
        checkPlace((LunaParser.StoredShapeContext) child, ctx);
      } else if (child instanceof LunaParser.VariableContext) {
        music.add((LunaParser.VariableContext) child);
      } else if (child instanceof ParserRuleContext) {
        ParserRuleContext block = (ParserRuleContext) child;
        String name = block.getToken(LunaLexer.ID, 0).getText();
        if (defined.containsKey(name)) {
          throw CompileError.at(
              block, "'" + name + "' already defined on line " + defined.get(name));
        }
        defined.put(name, block.start.getLine());
        if (block instanceof LunaParser.MusicContext) {
          music.add((LunaParser.MusicContext) block);
        }
      }
    }
    for (ParseTree use : Trees.findAllRuleNodes(ctx, LunaParser.RULE_named)) {
      used.add(((LunaParser.NamedContext) use).MUSIC_NAME().getText().substring(1));
    }
    checkNames(ctx, defined);
    TagReader.checkNames(ctx);
    for (LunaParser.StoredShapeContext shape : ctx.storedShape()) {
      StoredShape.add(shape, new ItemReader(music));
    }
    return visitChildren(ctx);
  }

  /** \melody is either a block or a variable; only variables can come more than once */
  private static void checkNames(LunaParser.FileContext file, Map<String, Integer> blocks) {
    for (LunaParser.VariableContext variable : file.variable()) {
      String name = VariableTable.name(variable.start);
      if (blocks.containsKey(name)) {
        throw CompileError.at(
            variable, "'" + name + "' is also a block, on line " + blocks.get(name));
      }
    }
  }

  /** Others would also use a shape in the scores before it */
  private static void checkPlace(LunaParser.StoredShapeContext shape, LunaParser.FileContext file) {
    boolean isAfterScore =
        !file.score().isEmpty()
            && file.score(0).start.getTokenIndex() < shape.start.getTokenIndex();
    if (isAfterScore) {
      throw CompileError.at(
          shape, "a \\storePredefinedDiagram is for all scores: write it before the first one");
    }
  }

  /** score name << \new Staff { ... } >> -> pub fn name() -> Score { ... }, also in SCORES */
  @Override
  public Void visitScore(LunaParser.ScoreContext ctx) {
    try {
      Sheet.Score score = new MusicReader(music).score(ctx);
      emit(new RustMusic(imports).function(score));
      scores.append("    (\"" + score.name + "\", " + RustName.of(score.name) + "),\n");
    } catch (CompileError error) {
      throw music.withUse(error, ctx, ctx.name.getText());
    }
    return defaultResult();
  }

  /**
   * music name { d4 e fis } -> pub fn name() -> Vec<Event> { vec![...] }
   *
   * <p>Music may need what is around it where it is used: it has only a \key, for example, or a
   * slur that ends after it. Then it has no function of its own, and is checked where it is used
   */
  @Override
  public Void visitMusic(LunaParser.MusicContext ctx) {
    try {
      Sheet.Block block = new MusicReader(music).block(ctx);
      emit(new RustMusic(imports).function(block));
    } catch (CompileError error) {
      if (used.contains(ctx.name.getText())) {
        return defaultResult();
      }
      throw music.withUse(error, ctx, ctx.name.getText());
    }
    return defaultResult();
  }

  /** Its music is only in what uses it */
  @Override
  public Void visitVariable(LunaParser.VariableContext ctx) {
    return defaultResult();
  }

  private void emit(List<String> lines) {
    if (out.length() > 0) {
      out.append('\n');
    }
    for (String line : lines) {
      out.append(line).append('\n');
    }
  }

  public String getOutput() {
    if (imports.isEmpty()) {
      return out.toString();
    }
    return "use diana_music::{" + String.join(", ", imports) + "};\n\n" + table() + out;
  }

  /** For whoever looks for a score by its name; a file with only music has no table */
  private String table() {
    if (scores.length() == 0) {
      return "";
    }
    return "pub type NamedScore = (&'static str, fn() -> Score);\n\n"
        + "pub const SCORES: &[NamedScore] = &[\n"
        + scores
        + "];\n\n";
  }
}
