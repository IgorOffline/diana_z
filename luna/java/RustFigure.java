package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Set;
import luna.FigureLine.Figure;
import luna.FigureLine.FigureStack;

/** Writes figured bass as Rust, for RustMusic */
final class RustFigure {
  private final Set<String> imports;
  private final RustMusic writer;

  RustFigure(Set<String> imports, RustMusic writer) {
    this.imports = imports;
    this.writer = writer;
  }

  /** The figure_lines of a Score */
  List<String> lines(List<FigureLine> figureLines) {
    List<String> lines = new ArrayList<String>();
    if (figureLines.isEmpty()) {
      lines.add("        figure_lines: Vec::new(),");
      return lines;
    }
    imports.add("FigureLine");
    lines.add("        figure_lines: vec![");
    for (FigureLine line : figureLines) {
      lines.add("            FigureLine {");
      lines.add("                staff: " + line.staff + ",");
      lines.add("                is_under: " + line.isUnder + ",");
      lines.add("                stacks: vec![");
      for (FigureStack stack : line.stacks) {
        lines.add("                    " + stack(stack) + ",");
      }
      lines.add("                ],");
      lines.add("            },");
    }
    lines.add("        ],");
    return lines;
  }

  private String stack(FigureStack stack) {
    imports.add("FigureStack");
    List<String> figures = new ArrayList<String>();
    for (Figure figure : stack.figures) {
      figures.add(figure(figure));
    }
    return "FigureStack { length: "
        + writer.length(stack.length)
        + ", figures: vec!["
        + String.join(", ", figures)
        + "], has_lines: "
        + stack.hasLines
        + " }";
  }

  /** Figure::number(6).with_accidental(Accidental::Sharp).bracket_start() */
  private String figure(Figure figure) {
    imports.add("Figure");
    String rust = "Figure::empty()";
    if (figure.number.isPresent()) {
      rust = "Figure::number(" + figure.number.get() + ")";
    } else if (figure.words.isPresent()) {
      rust = "Figure::words(\"" + figure.words.get() + "\")";
    }
    if (figure.accidental.isPresent()) {
      imports.add("Accidental");
      rust += figure.hasBracketedAccidental ? ".with_bracketed_accidental(" : ".with_accidental(";
      rust += "Accidental::" + figure.accidental.get() + ")";
    }
    if (figure.sign.isPresent()) {
      imports.add("FigureSign");
      rust += ".with_sign(FigureSign::" + figure.sign.get() + ")";
    }
    if (figure.startsBracket) {
      rust += ".bracket_start()";
    }
    if (figure.endsBracket) {
      rust += ".bracket_end()";
    }
    return figure.isWrittenAgain ? rust + ".written_again()" : rust;
  }
}
