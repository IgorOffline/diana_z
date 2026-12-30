using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Diana may only depend on permissively licensed crates</summary>
[TestFixture]
public class LicenseTest
{
    // MPL-2.0: copyleft covers only the MPL files themselves, and Diana does not alter any of them
    // (zgui needs them, through stylo); changing an MPL file would mean sharing that change under
    // the MPL
    private static readonly HashSet<string> allowed = new HashSet<string>
    {
        "0BSD", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "BSL-1.0", "CC0-1.0", "ISC", "MIT",
        "MIT-0", "MPL-2.0", "Unicode-3.0", "Unicode-DFS-2016", "Unlicense", "Zlib",
    };
    // Exceptions, written after WITH, that only add permissions
    private static readonly HashSet<string> allowedExceptions =
        new HashSet<string> { "LLVM-exception" };

    [Test]
    public void CargoKnowsTheOutsideCrates()
    {
        Assert.That(Cargo.Dependencies, Is.Not.Empty);
    }

    [Test]
    public void EveryOutsideCrateHasAnAllowedLicense()
    {
        List<string> problems = new List<string>();
        foreach (Dependency crate in Cargo.Dependencies)
        {
            string answer = "only a license file";
            if (crate.License is not null) answer = Judge(crate.License);
            if (answer != "allowed")
            {
                problems.Add(crate.Name + " " + crate.Version + ": " + answer + ", "
                    + (crate.License ?? ""));
            }
        }

        Assert.That(problems, Is.Empty);
    }

    [TestCase("MIT")]
    [TestCase("Apache-2.0")]
    [TestCase("Unlicense")]
    [TestCase("MIT OR Apache-2.0")]
    [TestCase("MIT/Apache-2.0")]
    [TestCase("Apache-2.0 / MIT")]
    [TestCase("(MIT OR Apache-2.0) AND Unicode-3.0")]
    [TestCase("Apache-2.0 WITH LLVM-exception OR Apache-2.0 OR MIT")]
    [TestCase("MIT OR Apache-2.0 OR LGPL-2.1-or-later")]
    // AND goes before OR
    [TestCase("MIT OR MIT AND LGPL-2.1-or-later")]
    [TestCase("MPL-2.0")]
    [TestCase("Apache-2.0 AND MPL-2.0")]
    public void AllowsPermissiveLicenses(string license)
    {
        Assert.That(Judge(license), Is.EqualTo("allowed"));
    }

    [TestCase("LGPL-2.1-or-later")]
    [TestCase("LGPL-3.0-only")]
    [TestCase("GPL-3.0-or-later")]
    [TestCase("AGPL-3.0-only")]
    [TestCase("EPL-2.0")]
    [TestCase("MIT AND LGPL-2.1")]
    [TestCase("MPL-2.0 AND GPL-3.0-only")]
    [TestCase("GPL-2.0 WITH Classpath-exception-2.0")]
    [TestCase("MIT WITH Some-unknown-exception")]
    public void RefusesOtherLicenses(string license)
    {
        Assert.That(Judge(license), Is.EqualTo("refused"));
    }

    [TestCase("")]
    [TestCase("MIT OR")]
    [TestCase("(MIT")]
    [TestCase("MIT)")]
    [TestCase("AND MIT")]
    [TestCase("MIT Apache-2.0")]
    [TestCase("MIT WITH")]
    public void NoticesLicensesItCannotRead(string license)
    {
        Assert.That(Judge(license), Is.EqualTo("unreadable"));
    }

    // Whether a license, written as an SPDX expression, lets Diana use the crate: allowed, refused
    // or unreadable
    private static string Judge(string license)
    {
        try
        {
            LicenseReader reader = new LicenseReader.Builder()
                .License(license)
                .Allowed(allowed)
                .AllowedExceptions(allowedExceptions)
                .Build();
            return reader.IsAllowed() ? "allowed" : "refused";
        }
        catch (FormatException)
        {
            return "unreadable";
        }
    }
}
