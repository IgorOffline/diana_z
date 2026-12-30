using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>Reads a license from left to right, one word at a time;
/// A OR B needs one side allowed, A AND B needs both, A WITH E needs both A and E;
/// the old A/B counts as A OR B;
/// a license that cannot be read is a FormatException</summary>
class LicenseReader
{
    readonly HashSet<string> allowed;
    readonly HashSet<string> allowedExceptions;

    readonly Queue<string> words = new Queue<string>();

    private LicenseReader(
        string license, HashSet<string> allowed, HashSet<string> allowedExceptions)
    {
        this.allowed = allowed;
        this.allowedExceptions = allowedExceptions;
        // ( ) and / are words of their own, even without spaces around them
        foreach (Match match in Regex.Matches(license, @"[()/]|[^\s()/]+"))
        {
            words.Enqueue(match.Value);
        }
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? license;
        HashSet<string>? allowed;
        HashSet<string>? allowedExceptions;

        public Builder License(string license)
        {
            this.license = license;
            return this;
        }

        public Builder Allowed(HashSet<string> allowed)
        {
            this.allowed = allowed;
            return this;
        }

        public Builder AllowedExceptions(HashSet<string> allowedExceptions)
        {
            this.allowedExceptions = allowedExceptions;
            return this;
        }

        public LicenseReader Build()
        {
            if (license is null || allowed is null || allowedExceptions is null)
            {
                throw new InvalidOperationException(
                    "a LicenseReader needs its license, allowed and allowedExceptions");
            }
            return new LicenseReader(license, allowed, allowedExceptions);
        }
    }

    public bool IsAllowed()
    {
        bool answer = Or();
        if (words.Count > 0) throw new FormatException();
        return answer;
    }

    // Both sides are always read, even when the first one already decides the answer, so no
    // words are left over; the same goes for And
    bool Or()
    {
        bool answer = And();
        while (Next("OR") || Next("/"))
        {
            bool other = And();
            answer = answer || other;
        }
        return answer;
    }

    bool And()
    {
        bool answer = One();
        while (Next("AND"))
        {
            bool other = One();
            answer = answer && other;
        }
        return answer;
    }

    bool One()
    {
        if (Next("("))
        {
            bool answer = Or();
            if (!Next(")")) throw new FormatException();
            return answer;
        }
        // MIT+ is MIT or a later version of it
        bool license = allowed.Contains(Name().TrimEnd('+'));
        if (!Next("WITH")) return license;
        bool exception = allowedExceptions.Contains(Name());
        return license && exception;
    }

    /// <summary>Takes the next word, which has to be a name</summary>
    string Name()
    {
        if (words.Count == 0) throw new FormatException();
        return Name(words.Dequeue());
    }

    // The word, which may not be one of the signs between names
    static string Name(string word)
    {
        switch (word)
        {
            case "(":
            case ")":
            case "/":
            case "AND":
            case "OR":
            case "WITH":
                throw new FormatException();
            default:
                return word;
        }
    }

    /// <summary>Takes the next word when it is this one</summary>
    bool Next(string word)
    {
        if (words.Count == 0 || words.Peek() != word) return false;
        words.Dequeue();
        return true;
    }
}
