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

    static int count = 0;
    static int failed = 0;

    public static void Equal(string name, object expected, object actual)
    {
        count++;
        if (expected.Equals(actual)) return;
        failed++;
        Console.Error.WriteLine("FAILED " + name);
        Console.Error.WriteLine("  expected: " + expected);
        Console.Error.WriteLine("  but was:  " + actual);
    }

    /// <summary>PASS when everything was equal; checking nothing is a FAIL too</summary>
    public static int Result()
    {
        string counted = (count - failed) + " of " + count;
        if (failed == 0 && count > 0)
        {
            Console.WriteLine("PASS: " + counted);
            return PASS;
        }
        Console.WriteLine("FAIL: " + counted);
        return FAIL;
    }
}
