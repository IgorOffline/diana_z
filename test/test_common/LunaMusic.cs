using System;
using System.Collections.Generic;
using System.Text;

/// <summary>Asks Diana's music crates about music written in Luna, all in one Rust program
/// </summary>
public class LunaMusic
{
    // Each piece of music asked about, by its kind and source, and the name of its function in
    // Rust; the same music asked twice gets the same name, so every test asks the same question
    // each time it runs
    private readonly Dictionary<string, string> names = new Dictionary<string, string>();
    private readonly StringBuilder musics = new StringBuilder();

    /// <summary>The Rust for some notes: c is C3, fis' is F#4 and bes is Bb3</summary>
    public string Part(string notes)
    {
        return Call("music", " { " + notes + " }\n");
    }

    /// <summary>The Rust for a score with these staves, such as \new Staff { c1 }, and maybe a
    /// \header { title = "Waltz" }</summary>
    public string Score(string staves, string header = "")
    {
        string source = " " + header + " << " + staves + " >>\n";
        return Call("score", source);
    }

    /// <summary>The Rust that calls the function for this music, which is only written
    /// once</summary>
    private string Call(string kind, string source)
    {
        if (!names.ContainsKey(kind + source))
        {
            string name = kind + "_" + names.Count;
            names.Add(kind + source, name);
            musics.Append(kind + " " + name + source);
        }
        return "&" + names[kind + source] + "()";
    }

    /// <summary>4/4 or 2,2,3 7/8 -> the Rust for that time signature</summary>
    public static string Time(string time)
    {
        string[] words = time.Split(' ');
        string groups = words.Length == 1 ? "" : words[0];
        string[] parts = words[words.Length - 1].Split('/');
        return "Time { beats: " + parts[0] + ", beat: " + Duration(parts[1]) + ", groups: &["
            + groups + "] }";
    }

    /// <summary>4/4, or 4/4 \partial 8. -> the Rust for that time signature and pickup</summary>
    public static string Meter(string meter)
    {
        string[] parts = meter.Split(@" \partial ");
        string pickup = parts.Length == 1 ? "None" : "Some(" + Length(parts[1]) + ")";
        return "Meter { time: " + Time(parts[0]) + ", pickup: " + pickup
            + ", changes: Vec::new(), partials: Vec::new(),"
            + " cadenzas: Vec::new() }";
    }

    /// <summary>fis \minor -> the Rust for that key</summary>
    public static string Key(string key)
    {
        string[] parts = key.Split(" \\");
        string mode = "Mode::" + char.ToUpperInvariant(parts[1][0]) + parts[1].Substring(1);
        return "Key { letter: " + Letter(parts[0]) + ", accidental: " + Accidental(parts[0])
            + ", mode: " + mode + " }";
    }

    /// <summary>fis -> the Rust for its sharp</summary>
    static string Accidental(string note)
    {
        switch (note.Substring(1))
        {
            case "": return "Accidental::Natural";
            case "is": return "Accidental::Sharp";
            case "es": return "Accidental::Flat";
            case "isis": return "Accidental::DoubleSharp";
            case "eses": return "Accidental::DoubleFlat";
            default: throw new ArgumentException("no accidental for " + note);
        }
    }

    /// <summary>4. -> the Rust for the length of a dotted quarter, and 4*2/3 for two thirds of one
    /// </summary>
    public static string Length(string length)
    {
        string[] parts = length.Split('*');
        string duration = parts[0].TrimEnd('.');
        int dots = parts[0].Length - duration.Length;
        string rust = "Length::new(" + Duration(duration) + ", " + dots + ")";
        return parts.Length == 1 ? rust : rust + ".multiplied(" + parts[1].Replace("/", ", ") + ")";
    }

    public static string Letter(string note)
    {
        return "Letter::" + char.ToUpperInvariant(note[0]);
    }

    static string Duration(string number)
    {
        switch (number)
        {
            case "\\longa": return "Duration::Longa";
            case "\\breve": return "Duration::DoubleWhole";
            case "1": return "Duration::Whole";
            case "2": return "Duration::Half";
            case "4": return "Duration::Quarter";
            case "8": return "Duration::Eighth";
            case "16": return "Duration::Sixteenth";
            case "32": return "Duration::ThirtySecond";
            case "64": return "Duration::SixtyFourth";
            case "128": return "Duration::HundredTwentyEighth";
            case "256": return "Duration::TwoHundredFiftySixth";
            default: throw new ArgumentException("no duration " + number);
        }
    }

    /// <summary>What each question, an expression in Rust, answers in one line; the functions they
    /// use are in <paramref name="rust"/></summary>
    public string[] Ask(string name, string[] crates, string rust, string[] questions)
    {
        string[] sources = { musics.ToString() };
        string music = Translator.Translate("luna", sources)[0];
        // Without a function, what came back is the mistake the translator found
        if (!music.Contains("fn ")) throw new Exception(music);

        StringBuilder program = new StringBuilder();
        program.Append("#![allow(warnings)]\n");
        program.Append(music + "\n");
        program.Append(rust + "\n");
        program.Append("fn main() {\n");
        foreach (string question in questions)
        {
            // A colon in front, so that an empty answer is still a line
            program.Append("    println!(\":{}\", " + question + ");\n");
        }
        program.Append("}\n");

        List<string> used = new List<string>(crates);
        used.Add("body/diana_music");
        string[] answers = RustProgram.Run(name, used.ToArray(), program.ToString());
        if (answers.Length != questions.Length)
        {
            throw new Exception(questions.Length + " questions got " + answers.Length + " answers");
        }
        for (int i = 0; i < answers.Length; i++) answers[i] = answers[i].Substring(1);
        return answers;
    }
}
