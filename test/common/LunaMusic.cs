#:include RustProgram.cs

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Asks Diana's music crates about music written in Luna, all in one Rust program
/// </summary>
static class LunaMusic
{
    static readonly List<string> musics = new();

    /// <summary>The Rust for some notes: c is C3, and fis' is F#4</summary>
    public static string Part(string notes)
    {
        musics.Add($"music part_{musics.Count} {{ {notes} }}\n");
        return $"&part_{musics.Count - 1}()";
    }

    /// <summary>4/4 -> the Rust for that time signature</summary>
    public static string Time(string time)
    {
        var parts = time.Split('/');
        return $"Time {{ beats: {parts[0]}, beat: {Duration(parts[1])} }}";
    }

    /// <summary>fis \minor -> the Rust for that key</summary>
    public static string Key(string key)
    {
        var parts = key.Split(" \\");
        var sharp = parts[0].EndsWith("is") ? "true" : "false";
        var mode = parts[1] == "major" ? "Major" : "Minor";
        return $"Key {{ letter: {Letter(parts[0])}, sharp: {sharp}, mode: Mode::{mode} }}";
    }

    /// <summary>4. -> the Rust for the length of a dotted quarter</summary>
    public static string Length(string length)
    {
        var duration = length.TrimEnd('.');
        return $"Length::new({Duration(duration)}, {length.Length - duration.Length})";
    }

    public static string Letter(string note) => $"Letter::{char.ToUpperInvariant(note[0])}";

    static string Duration(string number) => "Duration::" + number switch
    {
        "1" => "Whole",
        "2" => "Half",
        "4" => "Quarter",
        "8" => "Eighth",
        "16" => "Sixteenth",
        _ => throw new ArgumentException($"no duration {number}"),
    };

    /// <summary>What each question, an expression in Rust, answers in one line; the functions they
    /// use are in <paramref name="rust"/></summary>
    public static string[] Ask(string name, string[] crates, string rust, string[] questions)
    {
        var music = Translator.Translate("luna", new[] { string.Concat(musics) }).Single();
        if (!music.Contains("fn ")) throw new Exception(music);
        var answers = RustProgram.Run(name, crates.Append("body/diana_music").ToArray(), $$"""
            #![allow(warnings)]
            {{music}}
            {{rust}}
            fn main() {
                {{string.Concat(questions.Select(question => $"println!(\":{{}}\", {question});\n"))}}
            }
            """);
        if (answers.Length != questions.Length)
            throw new Exception($"{questions.Length} questions got {answers.Length} answers");
        return answers.Select(answer => answer[1..]).ToArray();
    }
}
