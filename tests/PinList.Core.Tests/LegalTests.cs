using PinList;
using Xunit;

namespace PinList.Tests;

/// <summary>The licenses built into PinList (THIRD-PARTY-NOTICES.txt).</summary>
public class LegalTests
{
    /// <summary>Each of these ships inside an app, and its license asks for the text to come with it.</summary>
    [Theory]
    [InlineData("Avalonia")]
    [InlineData("Inter")]
    [InlineData("Fluent UI System Icons")]
    [InlineData("SkiaSharp and HarfBuzzSharp")]
    [InlineData("ANGLE")]
    [InlineData("MicroCom")]
    [InlineData("Tmds.DBus")]
    [InlineData(".NET")]
    [InlineData("Google Play services")]
    [InlineData("AndroidX, Kotlin and other Android libraries")]
    [InlineData("Third-party software in Avalonia")]
    [InlineData("Third-party software in SkiaSharp and HarfBuzzSharp")]
    [InlineData("Third-party software in Google Play services")]
    [InlineData("Third-party software in .NET")]
    public void The_licenses_name_everything_inside_the_apps(string name)
    {
        var line = new string('=', 80);
        Assert.Contains(Legal.Licenses(), p => p.StartsWith($"{line}\n{name}\n", StringComparison.Ordinal));
    }

    [Fact]
    public void The_licenses_have_the_texts_themselves()
    {
        var all = string.Join("\n", Legal.Licenses());
        Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", all);
        Assert.Contains("Apache License", all);
        Assert.Contains("Copyright (c) 2011 Google Inc. All rights reserved.", all); // Skia
        Assert.DoesNotContain("\uFFFD", all); // no broken characters
    }

    [Fact]
    public void Paragraphs_are_split_at_empty_lines()
    {
        Assert.Equal(new[] { "One\n  two", "Three" }, Legal.Paragraphs("\r\nOne\r\n  two\r\n\r\n\r\n\r\nThree\r\n"));
        Assert.Empty(Legal.Paragraphs(""));
    }

    [Fact]
    public void Lines_that_belong_together_become_one()
    {
        const string Long = "Permission is hereby granted, free of charge, to any person who";
        Assert.Equal($"{Long} obtains a copy\nof it", Legal.Reflow($"   {Long}\n   obtains a copy\n   of it"));
        Assert.Equal($"* {Long} has it", Legal.Reflow($"  * {Long}\n    has it")); // an entry of a list
    }

    [Theory]
    [InlineData("Copyright 2011 Somebody")]
    [InlineData("* the next entry")]
    [InlineData("2. the next entry")]
    [InlineData("(b) the next entry")]
    [InlineData("// a comment")]
    public void Lines_that_start_something_new_stay_lines(string next)
    {
        var text = $"Copyright 2010 Somebody with a very long name, and all the others\n{next}";
        Assert.Equal(text, Legal.Reflow(text));
    }

    [Fact]
    public void The_heading_of_a_part_keeps_its_lines()
    {
        var line = new string('=', 80);
        var heading = $"{line}\nName\nAbout something that is rather long and has many words in it, see\n{line}";
        Assert.Equal(heading, Legal.Reflow(heading));
        Assert.Equal($"{line}\nName", Legal.Reflow($"{line}\nName"));
    }

    [Fact]
    public void The_privacy_policy_is_on_the_website()
    {
        Assert.Equal("https://filipraic.github.io/pin-list/privacy", Legal.PrivacyPolicyPage);
    }
}
