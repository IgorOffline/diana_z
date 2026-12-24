package luna;

import compiler.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.TreeSet;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Emits Rust source from a Luna parse tree: one function per music block or score, read and checked
 * by MusicReader, then written by RustMusic
 */
public class LunaVisitor extends LunaParserBaseVisitor<Void> {

  /** Music builds diana_music values, so it only makes sense inside a crate: --module */
  private final boolean module;

  private final StringBuilder out = new StringBuilder();

  /** diana_music names the music uses, imported at the top of the file */
  private final Set<String> imports = new TreeSet<String>();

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
      if (child instanceof ParserRuleContext) {
        ParserRuleContext block = (ParserRuleContext) child;
        String name = block.getToken(LunaLexer.ID, 0).getText();
        if (defined.containsKey(name)) {
          throw CompileError.at(
              block, "'" + name + "' already defined on line " + defined.get(name));
        }
        defined.put(name, block.start.getLine());
      }
    }
    return visitChildren(ctx);
  }

  /** score name << \new Staff { ... } >> -> pub fn name() -> Score { ... } */
  @Override
  public Void visitScore(LunaParser.ScoreContext ctx) {
    Music.Score score = new MusicReader().score(ctx);
    emit(new RustMusic(imports).function(score));
    return null;
  }

  /** music name { d4 e fis } -> pub fn name() -> Vec<Event> { vec![...] } */
  @Override
  public Void visitMusic(LunaParser.MusicContext ctx) {
    Music.Block block = new MusicReader().block(ctx);
    emit(new RustMusic(imports).function(block));
    return null;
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
    return "use diana_music::{" + String.join(", ", imports) + "};\n\n" + out;
  }
}
