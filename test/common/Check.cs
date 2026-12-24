#:property LangVersion=11
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA2266

using System;

/// <summary>What every test in the test folder shares: it compares and counts, and its result is
/// what the program returns, as in C. A test goes on after a failure, so one run shows them all
/// </summary>
static class Check
{
    const int PASS = 0;
    const int FAIL = 1;

    static int count;
    static int failed;

    public static void Equal(string name, object expected, object actual)
    {
        count++;
        if (Equals(expected, actual)) return;
        failed++;
        Console.Error.WriteLine($"""
            FAILED {name}
              expected: {expected}
              but was:  {actual}
            """);
    }

    /// <summary>PASS when everything was equal; checking nothing is a FAIL too</summary>
    public static int Result()
    {
        var result = failed == 0 && count > 0 ? PASS : FAIL;
        Console.WriteLine($"{(result == PASS ? "PASS" : "FAIL")}: {count - failed} of {count}");
        return result;
    }
}
