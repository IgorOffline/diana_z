#:include common/RustProgram.cs

// Which page of the music a window shows after a key turns it, counted from 0

using System;
using System.Collections.Generic;

List<string> names = new List<string>();
List<string> questions = new List<string>();
List<string> expected = new List<string>();

Turns("Next", 0, 3, 1);
Turns("Next", 2, 3, 2);
Turns("Previous", 2, 3, 1);
Turns("Previous", 0, 3, 0);
Turns("First", 2, 3, 0);
Turns("First", 0, 3, 0);
Turns("Last", 0, 3, 2);
Turns("Last", 2, 3, 2);
// There is nothing to turn
Turns("Next", 0, 1, 0);
Turns("Previous", 0, 1, 0);
Turns("Last", 0, 1, 0);

string[] crates = { "body/diana_ui_spi" };
string source = "use diana_ui_spi::PageTurn;\nfn main() {\n" + string.Concat(questions) + "}\n";
string[] answers = RustProgram.Run("page", crates, source);
Check.Equal("every question has an answer", questions.Count, answers.Length);
for (int i = 0; i < answers.Length; i++) Check.Equal(names[i], expected[i], answers[i]);

return Check.Result();

void Turns(string turn, int page, int count, int next)
{
    names.Add(turn + " from page " + page + " of " + count);
    questions.Add(
        "    println!(\"{}\", PageTurn::" + turn + ".from(" + page + ", " + count + "));\n");
    expected.Add(next.ToString());
}
