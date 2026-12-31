package luna;

/** The common shapes of chords on the usual strings of a guitar, from string 6 on */
final class GuitarShape {
  private GuitarShape() {}

  static ShapeTable table() {
    ShapeTable table = new ShapeTable("guitar-tuning");
    addShapes(table);
    addProposals(table);
    return table;
  }

  private static void addShapes(ShapeTable table) {
    table.add("c", "x;3-3;2-2;o;1-1;o;");
    table.add("c:m", "x;3-1-(;5-3;5-4;4-2;3-1-);");
    table.add("c:dim", "x;3-1;4-2;5-4;4-3;x;");
    table.add("c:dim7", "x;x;1-1;2-3;1-2;2-4;");
    table.add("c:maj7", "x;3-3;2-2;o;o;o;");
    table.add("c:m7", "x;3-1-(;5-3;3-1;4-2;3-1-);");
    table.add("c:9", "x;3-2;2-1;3-3-(;3-3;3-3-);");
    table.add("cis", "x;x;3-3;1-1-(;2-2;1-1-);");
    table.add("cis:m", "x;x;2-2;1-1;2-3;o;");
    table.add("cis:aug", "x;4-4;3-3;2-1;2-2;x;");
    table.add("cis:dim7", "x;x;2-1;3-3;2-2;3-4;");
    table.add("cis:maj7", "x;4-4;3-3;1-1-(;1-1;1-1-);");
    table.add("cis:9", "x;4-2;3-1;4-3-(;4-3;4-3-);");
    table.add("d", "x;x;o;2-1;3-3;2-2;");
    table.add("d:m", "x;x;o;2-2;3-3;1-1;");
    table.add("d:aug", "x;x;o;3-2;3-3;2-1;");
    table.add("d:dim", "x;x;o;1-1-(;3-3;1-1-);");
    table.add("d:dim7", "x;x;o;1-1;o;1-2;");
    table.add("d:7", "x;x;o;2-2;1-1;2-3;");
    table.add("d:maj7", "x;x;o;2-1;2-2;2-3;");
    table.add("d:m7", "x;x;o;2-2;1-1-(;1-1-);");
    table.add("d:9", "x;5-2;4-1;5-3-(;5-3;5-3-);");
    table.add("ees", "x;x;5-3;3-1-(;4-2;3-1-);");
    table.add("ees:dim7", "x;x;1-1;2-3;1-2;2-4;");
    table.add("ees:7", "x;x;1-1;3-3;2-2;3-4;");
    table.add("ees:maj7", "x;x;1-1;3-2;3-3;3-4;");
    table.add("ees:9", "x;6-2;5-1;6-3-(;6-3;6-3-);");
    table.add("e", "o;2-2;2-3;1-1;o;o;");
    table.add("e:m", "o;2-2;2-3;o;o;o;");
    table.add("e:dim7", "x;x;2-1;3-3;2-2;3-4;");
    table.add("e:7", "o;2-2;o;1-1;o;o;");
    table.add("e:m7", "o;2-2;o;o;o;o;");
    table.add("e:9", "o;2-2;o;1-1;o;2-3;");
    table.add("f", "1-1-(;3-3;3-4;2-2;1-1;1-1-);");
    table.add("f:m", "1-1-(;3-3;3-4;1-1;1-1;1-1-);");
    table.add("f:dim7", "x;x;o;1-1;o;1-2;");
    table.add("f:7", "1-1-(;3-3;1-1;2-2;1-1;1-1-);");
    table.add("f:maj7", "x;x;3-3;2-2;1-1;o;");
    table.add("f:m7", "1-1-(;3-3;1-1;1-1;1-1;1-1-);");
    table.add("f:9", "1-1-(;3-3;1-1;2-2;1-1-);3-4;");
    table.add("fis", "2-1-(;4-3;4-4;3-2;2-1;2-1-);");
    table.add("fis:m", "2-1-(;4-3;4-4;2-1;2-1;2-1-);");
    table.add("fis:dim7", "x;x;1-1;2-3;1-2;2-4;");
    table.add("fis:7", "2-1-(;4-3;2-1;3-2;2-1;2-1-);");
    table.add("fis:maj7", "x;x;4-4;3-3;2-2;1-1;");
    table.add("fis:m7", "2-1-(;4-3;2-1;2-1;2-1;2-1-);");
    table.add("fis:9", "2-1-(;4-3;2-1;3-2;2-1-);4-4;");
    table.add("g", "3-2;2-1;o;o;o;3-3;");
    table.add("g:m", "3-1-(;5-3;5-4;3-1;3-1;3-1-);");
    table.add("g:dim7", "x;x;2-1;3-3;2-2;3-4;");
    table.add("g:7", "3-3;2-2;o;o;o;1-1;");
    table.add("g:maj7", "x;x;5-4;4-3;3-2;2-1;");
    table.add("g:m7", "3-1-(;5-3;3-1;3-1;3-1;3-1-);");
    table.add("g:9", "3-1-(;5-3;3-1;4-2;3-1-);5-4;");
    table.add("aes", "4-1-(;6-3;6-4;5-2;4-1;4-1-);");
    table.add("aes:m", "4-1-(;6-3;6-4;4-1;4-1;4-1-);");
    table.add("aes:dim7", "x;x;o;1-1;o;1-2;");
    table.add("aes:7", "4-1-(;6-3;4-1;5-2;4-1;4-1-);");
    table.add("aes:m7", "4-1-(;6-3;4-1;4-1;4-1;4-1-);");
    table.add("aes:9", "4-1-(;6-3;4-1;5-2;4-1-);6-4;");
    table.add("a", "x;o;2-1;2-2;2-3;o;");
    table.add("a:m", "x;o;2-2;2-3;1-1;o;");
    table.add("a:aug", "x;o;3-4;2-2;2-3;1-1;");
    table.add("a:dim", "x;o;1-1;2-2;1-3;x;");
    table.add("a:dim7", "x;x;1-1;2-3;1-2;2-4;");
    table.add("a:7", "x;o;2-1;o;2-3;o;");
    table.add("a:maj7", "x;o;2-2;1-1;2-3;o;");
    table.add("a:m7", "x;o;2-2;o;1-1;o;");
    table.add("a:9", "5-1-(;7-3;5-1;6-2;5-1-);7-4;");
    table.add("bes", "x;1-1-(;3-2;3-3;3-4;1-1-);");
    table.add("bes:m", "x;1-1-(;3-3;3-4;2-2;1-1-);");
    table.add("bes:dim", "x;1-1;2-2;3-4;2-3;x;");
    table.add("bes:dim7", "x;x;2-1;3-3;2-2;3-4;");
    table.add("bes:7", "x;1-1-(;3-2;1-1;3-3;1-1-);");
    table.add("bes:m7", "x;1-1-(;3-3;1-1;2-2;1-1-);");
    table.add("bes:9", "6-1-(;8-3;6-1;7-2;6-1-);8-4;");
    table.add("b", "x;2-1-(;4-2;4-3;4-4;2-1-);");
    table.add("b:m", "x;2-1-(;4-3;4-4;3-2;2-1-);");
    table.add("b:dim", "x;2-1;3-2;4-4;3-3;x;");
    table.add("b:dim7", "x;x;o;1-1;o;1-2;");
    table.add("b:7", "x;2-2;1-1;2-3;o;2-4;");
    table.add("b:maj7", "x;2-1;4-3;3-2;4-4;x;");
    table.add("b:m7", "x;2-1-(;4-3;2-1;3-2;2-1-);");
    table.add("b:9", "x;2-2;1-1;2-3-(;2-3;2-3-);");
  }

  /** There is no one shape that all agree on for these */
  private static void addProposals(ShapeTable table) {
    table.propose("c:aug", "x;3-3;2-2;1-1;1-1;o;");
    table.propose("c:7", "x;3-3;2-2;3-4;1-1;o;");
    table.propose("cis:dim", "x;4-1;5-2;6-4;5-3;x;");
    table.propose("cis:7", "x;4-3;3-2;4-4;2-1;x;");
    table.propose("cis:m7", "x;4-1;6-3;4-1;5-2;4-1;");
    table.propose("ees:m", "x;x;4-3;3-2;4-4;2-1;");
    table.propose("ees:aug", "x;6-4;5-3;4-1;4-2;x;");
    table.propose("ees:dim", "x;6-1;7-2;8-4;7-3;x;");
    table.propose("ees:m7", "x;x;1-1;3-4;2-2;2-2;");
    table.propose("e:aug", "o;3-3;2-2;1-1;1-1;o;");
    table.propose("e:dim", "o;1-1;2-2;o;x;x;");
    table.propose("e:maj7", "o;2-3;1-1;1-2;o;o;");
    table.propose("f:aug", "x;x;3-4;2-2;2-3;1-1;");
    table.propose("f:dim", "x;x;3-4;1-1;o;1-2;");
    table.propose("fis:aug", "x;x;4-4;3-2;3-3;2-1;");
    table.propose("fis:dim", "x;x;4-4;2-2;1-1;2-3;");
    table.propose("g:aug", "3-3;2-2;1-1;o;o;3-4;");
    table.propose("g:dim", "x;x;5-4;3-2;2-1;3-3;");
    table.propose("aes:aug", "x;x;6-4;5-2;5-3;4-1;");
    table.propose("aes:dim", "x;x;6-4;4-2;3-1;4-3;");
    table.propose("aes:maj7", "4-1;x;5-3;5-4;4-2;x;");
    table.propose("bes:aug", "x;5-4;4-3;3-1;3-2;x;");
    table.propose("bes:maj7", "x;1-1;3-3;2-2;3-4;1-1;");
    table.propose("b:aug", "x;2-2;1-1;o;o;3-4;");
  }
}
