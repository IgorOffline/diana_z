using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

/// <summary>
/// The base class of tests that ask Java or Rust something.
///
/// Starting Java or compiling Rust takes seconds, which is too slow to do for every test. So before
/// the first test of a class, all its tests are tried once, only to collect their questions. Those
/// are answered together, and then NUnit runs the tests as usual, with the answers ready.
///
/// A test calls Answer once, and compares what it returns: while the questions are collected, the
/// first call stops the test, so a second question would never be asked.
/// </summary>
public abstract class BatchedTest
{
    private readonly List<string> questions = new List<string>();
    private readonly Dictionary<string, string> answers = new Dictionary<string, string>();
    private bool collecting;

    /// <summary>The answers to all the questions, in the same order</summary>
    protected abstract string[] AnswerAll(string[] questions);

    /// <summary>While the questions are collected, notes this one and stops the test; when the
    /// tests run, its answer</summary>
    protected string Answer(string question)
    {
        if (collecting)
        {
            if (!questions.Contains(question)) questions.Add(question);
            // The test stops here, as there is no answer to compare yet
            throw new QuestionCollected();
        }
        if (!answers.ContainsKey(question))
        {
            // It was not collected, so it is a second question of the same test
            throw new InvalidOperationException("a test can only call Answer once");
        }
        return answers[question];
    }

    [OneTimeSetUp]
    public void AnswerTheQuestionsOfAllTests()
    {
        collecting = true;
        CollectFrom(TestExecutionContext.CurrentContext.CurrentTest);
        collecting = false;

        string[] all = AnswerAll(questions.ToArray());
        if (all.Length != questions.Count)
        {
            throw new InvalidOperationException(
                questions.Count + " questions got " + all.Length + " answers");
        }
        for (int i = 0; i < all.Length; i++) answers[questions[i]] = all[i];
    }

    // Goes through the tests of the class: each [TestCase] of a method is a test of its own,
    // with its own arguments
    private void CollectFrom(ITest test)
    {
        foreach (ITest child in test.Tests) CollectFrom(child);
        IMethodInfo? method = test.Method;
        if (test.IsSuite || method is null) return;
        try
        {
            method.Invoke(this, test.Arguments);
        }
        catch (Exception)
        {
            // Either the question is collected, or the test has a mistake, which NUnit reports
            // when it runs the test
        }
    }

    private class QuestionCollected : Exception
    {
    }
}
