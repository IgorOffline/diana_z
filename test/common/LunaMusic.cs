#:include RustProgram.cs

using System;
using System.Collections.Generic;
using System.Text;

/// <summary>Asks Diana's music crates about music written in Luna, all in one Rust program
/// </summary>
static class LunaMusic
{
    static readonly List<string> musics = new List<string>();

    /// <summary>The Rust for some notes: c is C3, fis' is F#4 and bes is Bb3</summary>
    public static string Part(string notes)
    {
        string name = "part_" + musics.Count;
        musics.Add("music " + name + " { " + notes + " }\n");
        return "&" + name + "()";
    }

    /// <summary>4/4 -> the Rust for that time signature</summary>
    public static string Time(string time)
    {
        string[] parts = time.Split('/');
        return "Time { beats: " + parts[0] + ", beat: " + Duration(parts[1]) + " }";
    }

    /// <summary>4/4, or 4/4 \partial 8. -> the Rust for that time signature and pickup</summary>
    public static string Meter(string meter)
    {
        string[] parts = meter.Split(@" \partial ");
        string pickup = parts.Length == 1 ? "None" : "Some(" + Length(parts[1]) + ")";
        return "Meter { time: " + Time(parts[0]) + ", pickup: " + pickup
            + ", changes: Vec::new() }";
    }

    /// <summary>fis \minor -> the Rust for that key</summary>
    public static string Key(string key)
    {
        string[] parts = key.Split(" \\");
        string mode = parts[1] == "major" ? "Mode::Major" : "Mode::Minor";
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
            default: throw new ArgumentException("no accidental for " + note);
        }
    }

    /// <summary>4. -> the Rust for the length of a dotted quarter</summary>
    public static string Length(string length)
    {
        string duration = length.TrimEnd('.');
        int dots = length.Length - duration.Length;
        return "Length::new(" + Duration(duration) + ", " + dots + ")";
    }

    public static string Letter(string note)
    {
        return "Letter::" + char.ToUpperInvariant(note[0]);
    }

    static string Duration(string number)
    {
        switch (number)
        {
            case "1": return "Duration::Whole";
            case "2": return "Duration::Half";
            case "4": return "Duration::Quarter";
            case "8": return "Duration::Eighth";
            case "16": return "Duration::Sixteenth";
            case "32": return "Duration::ThirtySecond";
            case "64": return "Duration::SixtyFourth";
            default: throw new ArgumentException("no duration " + number);
        }
    }

    /// <summary>What each question, an expression in Rust, answers in one line; the functions they
    /// use are in <paramref name="rust"/></summary>
    public static string[] Ask(string name, string[] crates, string rust, string[] questions)
    {
        string[] sources = { string.Concat(musics) };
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
        // Drops the : that every line starts with
        for (int i = 0; i < answers.Length; i++) answers[i] = answers[i].Substring(1);
        return answers;
    }
}
