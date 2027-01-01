using NUnit.Framework;

/// <summary>
/// Rests, lengths alone, q, skips, lengths with a factor, and the octaves of relative, fixed and
/// transposed music
/// </summary>
public partial class LunaNoteTest
{
    // Rests for whole bars, however long they are: one event for each bar
    [TestCase("R1 c2 d", "- Bar4_Quarter, C3 Half, D3 Half")]
    [TestCase(
        "R1*3 R c1",
        "1:16: 'R' needs a length, like R4: the one before it has a *, which is not repeated")]
    [TestCase(
        "c1 R R2*4 R1 * 1",
        "C3 Whole, - Bar4_Quarter, - Bar4_Quarter, - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\time 3/4 R2.*2 R1*3/4 \time 5/4 R1*5/4",
        "- Bar3_Quarter in 3/4, - Bar3_Quarter, - Bar3_Quarter, - Bar5_Quarter in 5/4")]
    // The marks are at the first bar, and the changes before it too
    [TestCase(
        @"\key d \major R1*2\p\< c1\f",
        "- Bar4_Quarter p < in D major, - Bar4_Quarter, C3 Whole f")]
    [TestCase(@"\repeat volta 2 { R1*2 }", "|: - Bar4_Quarter, - Bar4_Quarter :| 2")]
    [TestCase(@"R1\fermata", "- Bar4_Quarter fermata")]
    [TestCase(
        @"R1*2\fermata",
        @"1:15: this R rests for 2 bars: write the one with the \fermata by itself")]
    [TestCase(
        @"R1*2\longfermata",
        @"1:15: this R rests for 2 bars: write the one with the \longfermata by itself")]
    [TestCase("R1 d", "- Bar4_Quarter, D3 Whole")]
    [TestCase(
        "R1*2 d",
        "1:16: 'd' needs a length, like d4: the one before it has a *, which is not repeated")]
    [TestCase("R2", "1:11: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase(
        "c4 R1", "1:14: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase(
        @"\time 3/4 R1",
        "1:21: an R rests for whole bars, like R1*3/4 in 3/4: write r for any other rest")]
    // The second ending starts a bar inside the one before it
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { R2 } { c1 } }",
        "1:51: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase("R1*0", "1:14: a length can be multiplied by 1 to 9999, not 0")]
    [TestCase("R1*1/0", "1:14: a length can be multiplied by 1 to 9999, not 1/0")]
    [TestCase("R1*10000", "1:14: a length can be multiplied by 1 to 9999, not 10000")]
    [TestCase(
        "R1*5/7", "1:11: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase("R1*5/11", "1:14: an R rests for whole bars, and no bar is this long")]
    [TestCase(
        @"\tuplet 3/2 { R1 c2 }",
        "1:25: a tuplet cannot have an R, which rests for whole bars: use r")]
    // Several bars in one: each later bar goes on from the one before, for all staves to agree on
    [TestCase(
        @"\compressMMRests { R1*3 c1 R1 } R1*2",
        "- Bar4_Quarter, - Bar4_Quarter goes on, - Bar4_Quarter goes on, C3 Whole, - Bar4_Quarter,"
            + " - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\compressMMRests R1*2\fermata R1*2",
        "- Bar4_Quarter fermata, - Bar4_Quarter goes on, - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\compressEmptyMeasures R1*2 \compressMMRests { R1 } R1*2 \expandEmptyMeasures R1*2",
        "- Bar4_Quarter, - Bar4_Quarter goes on, - Bar4_Quarter, - Bar4_Quarter,"
            + " - Bar4_Quarter goes on, - Bar4_Quarter, - Bar4_Quarter")]
    [TestCase(
        @"\relative \compressMMRests { c'1 R1*2 g }",
        "1:49: 'g' needs a length, like g4: the one before it has a *, which is not repeated")]
    [TestCase(
        @"\relative \compressMMRests { c'1 R1*2 g1 }",
        "C4 Whole, - Bar4_Quarter, - Bar4_Quarter goes on, G3 Whole")]
    [TestCase(
        @"\compressMMRests R2",
        "1:28: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase("R1-.", "1:13: a rest cannot have a -., only a note can")]
    public void RestsForWholeBars(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A length alone: the last note or chord again, but not its marks
    [TestCase(@"c4-1\p 8. 16\f 2", "C3 Quarter p finger 1, C3 Eighth., C3 Sixteenth f, C3 Half")]
    [TestCase("<c e>4 8 d 4~ 4", "<C3 E3> Quarter, <C3 E3> Eighth, D3 Quarter~, D3 Quarter")]
    // This 4 belongs to the r, as spaces do not matter
    [TestCase(
        "c8 r 4 4 <d f>8 e q 8 8",
        "C3 Eighth, - Quarter, C3 Quarter, <D3 F3> Eighth, E3 Eighth, <D3 F3> Eighth,"
            + " <D3 F3> Eighth")]
    [TestCase(
        @"\relative { c'4 4 g'4 4 \transpose c d { 4 } a }",
        "C4 Quarter, C4 Quarter, G4 Quarter, G4 Quarter, G4 Quarter, A4 Quarter")]
    [TestCase(
        @"\tuplet 3/2 { c8 8 8 } 8[ 8] \grace 8 4 \grace { 8 8 } d4",
        "C3 Eighth/3, C3 Eighth/3, C3 Eighth/3!, C3 Eighth [, C3 Eighth ],"
            + " {C3 Eighth} C3 Quarter, {C3 Eighth, C3 Eighth} D3 Quarter")]
    [TestCase(
        @"e4 \repeat unfold 2 { 8 d } 4",
        "E3 Quarter, E3 Eighth, D3 Eighth, E3 Eighth, D3 Eighth, D3 Quarter")]
    [TestCase(
        "r4 4 c",
        "1:14: a length alone repeats the last note or chord, as in c4 8,"
            + " but there is none before it")]
    [TestCase(
        @"c4 \grace { 8 d } c4",
        "1:23: this length could mean the note before these grace notes or the one after it:"
            + " write out its notes")]
    [TestCase(
        @"c4 \tempo ""Allegro"" 4 c",
        @"1:31: a length right after the words of a \tempo is for its speed, as in \tempo ""Allegro"""
        + " 4 = 90: write out the note, like c4")]
    [TestCase(
        "c4 5", @"1:14: duration 5 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    public void LengthAlone(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // q: the notes of the last chord again, but not its marks
    [TestCase(
        @"<c e-3>4-.\p q q8\f q-1",
        "<C3 E3> Quarter p finger 3 for note 1 Staccato, <C3 E3> Quarter, <C3 E3> Eighth f,"
            + " <C3 E3> Eighth finger 1")]
    [TestCase("<c e>4 d r q", "<C3 E3> Quarter, D3 Quarter, - Quarter, <C3 E3> Quarter")]
    [TestCase(
        @"<c e>4~ q \grace q8 <d f>4 \grace <e g>8 q4",
        "<C3 E3> Quarter~, <C3 E3> Quarter, {<C3 E3> Eighth} <D3 F3> Quarter,"
            + " {<E3 G3> Eighth} <E3 G3> Quarter")]
    // As high as they were, and \relative goes on from the note before the q
    [TestCase(
        @"\transpose c d { <c e>4 q } \transpose c g { q } q",
        "<D3 F#3> Quarter, <D3 F#3> Quarter, <D3 F#3> Quarter, <D3 F#3> Quarter")]
    [TestCase(
        @"\relative { <c' e g>4 a' q f }",
        "<C4 E4 G4> Quarter, A4 Quarter, <C4 E4 G4> Quarter, F4 Quarter")]
    // The first q is the same in both passes, though another chord is before the second one
    [TestCase(
        @"<g b>4 \repeat unfold 2 { q8 <c e> } q4",
        "<G3 B3> Quarter, <G3 B3> Eighth, <C3 E3> Eighth, <G3 B3> Eighth, <C3 E3> Eighth,"
            + " <C3 E3> Quarter")]
    [TestCase(
        "c4 q", "1:14: a q repeats the last chord, as in <c e g>4 q, but there is none before it")]
    [TestCase(
        @"\grace { <c e>8 q d q } c4",
        "{<C3 E3> Eighth, <C3 E3> Eighth, D3 Eighth, <C3 E3> Eighth} C3 Quarter")]
    [TestCase(
        @"<c e>4 \grace { d8 q q <d f> } c4",
        "1:30: this q could mean the chord before these grace notes or the one after it: write"
            + " out its notes")]
    [TestCase(@"<c e>8 q:8", "1:19: this :8 must be shorter than its note, like c4:16 or c8:32")]
    public void QRepeatsTheLastChord(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A rest as high as a note, which is written like it
    [TestCase(@"c'4\rest d fis8.\rest\p", "- at C4 Quarter, D3 Quarter, - at F#3 Eighth. p")]
    [TestCase(
        @"\relative { c'4\rest g\rest e }", "- at C4 Quarter, - at G3 Quarter, E3 Quarter")]
    [TestCase(@"\transpose c d { c4\rest\fermata }", "- at D3 Quarter fermata")]
    [TestCase(@"\fixed c' { c4\rest d }", "- at C4 Quarter, D4 Quarter")]
    [TestCase(@"c4 d\rest 8", "C3 Quarter, - at D3 Quarter, C3 Eighth")]
    [TestCase(
        @"<< { c'4 b\rest } \\ { a,\rest e } >>",
        "C4 Quarter with {- at A2 Quarter, E3 Quarter}, - at B3 Quarter")]
    [TestCase(@"c8[ d\rest e]", "C3 Eighth [, - at D3 Eighth, E3 Eighth ]")]
    [TestCase(@"c4\rest-.", "1:18: a rest cannot have a -., only a note can")]
    [TestCase(@"c4~ c\rest", "1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase("c!4\\rest", "1:12: a rest has no accidental, so leave out this !")]
    [TestCase(@"<c e>4\rest", "1:17: " + MisplacedRest)]
    [TestCase(@"r4\rest", "1:13: " + MisplacedRest)]
    [TestCase(@"c4\p\rest", "1:15: " + MisplacedRest)]
    [TestCase(@"c4\rest\rest", "1:18: " + MisplacedRest)]
    [TestCase(
        @"\grace c8\rest d4",
        @"1:20: a grace note cannot have a \rest" + GraceNoteMarks)]
    [TestCase(
        @"\afterGrace c4\rest { d16 } e4",
        @"1:11: an \afterGrace starts with a note or chord, not a rest")]
    public void RestsAsHighAsNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string MisplacedRest =
        @"a \rest makes one note a rest at its height, so it comes right after that note and its"
        + @" length, like c4\rest or c4\rest\p";

    // s: time in which no rest is drawn
    [TestCase(
        @"c4 s s8. s16\p s4^""a""\< | s1\! d",
        "C3 Quarter, s Quarter, s Eighth., s Sixteenth p, s Quarter < over 'a', s Whole !,"
            + " D3 Whole")]
    [TestCase(@"s1*3\f c1", "s Whole f, s Whole, s Whole, C3 Whole")]
    [TestCase(
        @"\tuplet 3/2 { c8 s d } c8[ s c]",
        "C3 Eighth/3, s Eighth/3, D3 Eighth/3!, C3 Eighth [, s Eighth, C3 Eighth ]")]
    [TestCase(
        @"s1*2 c",
        @"1:16: 'c' needs a length, like c4: the one before it has a *, which is not repeated")]
    [TestCase(@"s4~ c", @"1:13: a rest cannot have a ~, only a note can")]
    [TestCase(@"c4~ s c", @"1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase(@"s1*0 c1", "C3 Whole")]
    // As few of them as possible, from the longest to the shortest
    [TestCase(
        @"s1*3/4\p c4 s4*1/16 s4.*2/3 s1*9/8 c2 s8 s32. s64",
        "s Half p, s Quarter, C3 Quarter, s SixtyFourth, s Quarter, s Whole, s Eighth, C3 Half,"
            + " s Eighth, s ThirtySecond., s SixtyFourth")]
    [TestCase(
        @"s4*2/3 c1",
        "s Quarter*2/3, C3 Whole")]
    [TestCase(@"s1*3/0 c1", @"1:14: a length can be multiplied by 1 to 9999, not 3/0")]
    public void SIsTimeWithoutARest(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \skip: the same, but later notes do not repeat its length, and it has no marks
    [TestCase(
        @"c4 \skip 2 d \skip 8*2 8 \skip 1*3/8 s",
        "C3 Quarter, s Half, D3 Quarter, s Eighth, s Eighth, D3 Eighth, s Quarter, s Eighth,"
            + " s Eighth")]
    [TestCase(@"\tuplet 3/2 { c8 \skip 8 d }", "C3 Eighth/3, s Eighth/3, D3 Eighth/3!")]
    [TestCase(
        @"\skip 4 c",
        @"1:19: 'c' needs a length, like c4: it is the first in its staff or music block,"
            + @" so there is no length to repeat")]
    [TestCase(
        @"c4 \skip 4*2/3",
        "C3 Quarter, s Quarter*2/3")]
    [TestCase(
        @"c4 \skip 3",
        @"1:20: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    public void Skip(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Its length and pitch count for what follows, but a q does not repeat its chord
    [TestCase(@"c4 \skip c8 d e", "C3 Quarter, s Eighth, D3 Eighth, E3 Eighth")]
    [TestCase(@"c4 \skip d8 4 e", "C3 Quarter, s Eighth, D3 Quarter, E3 Quarter")]
    [TestCase(@"c8 \skip c d", "C3 Eighth, s Eighth, D3 Eighth")]
    [TestCase(@"\relative c' { c4 \skip g' a }", "C4 Quarter, s Quarter, A4 Quarter")]
    [TestCase(
        @"<c e>4 \skip <d f>8 q \skip q2",
        "<C3 E3> Quarter, s Eighth, <C3 E3> Eighth, s Half")]
    [TestCase(
        @"<c \parenthesize e>4 \skip <d f>8 4 q",
        "<C3 E3> Quarter note 1 in parentheses, s Eighth, <D3 F3> Quarter,"
            + " <C3 E3> Quarter note 1 in parentheses")]
    [TestCase(@"\skip r8 d \skip s4*2 e2", "s Eighth, D3 Eighth, s Quarter, s Quarter, E3 Half")]
    [TestCase(@"\skip c4*2/3 d", "s Quarter*2/3, D3 Quarter*2/3")]
    [TestCase(@"\skip c4\p d", @"1:19: " + NoSkipSigns)]
    [TestCase(@"\skip c!4 d", @"1:18: " + NoSkipSigns)]
    [TestCase(@"\skip <c-. e>4 d", @"1:18: " + NoSkipSigns)]
    public void SkipOfANote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string NoSkipSigns =
        @"nothing is played or drawn for a \skip, so its note has only a pitch and a length";

    // c4*2/3: written as a quarter, but shorter, and so are the notes after it
    [TestCase(
        "c4*2/3 d r <c e> q q c8 c",
        "C3 Quarter*2/3, D3 Quarter*2/3, - Quarter*2/3, <C3 E3> Quarter*2/3, <C3 E3> Quarter*2/3,"
            + " <C3 E3> Quarter*2/3, C3 Eighth, C3 Eighth")]
    [TestCase(
        "c4*4/6 c2.*1/3 c8*2 c4*3/3",
        "C3 Quarter*2/3, C3 Half.*1/3, C3 Eighth*2/1, C3 Quarter")]
    [TestCase(
        "c8[*2/3 d e] c4", "1:14: a * is only right after a length, and only once, as in c4*2/3")]
    [TestCase(
        "c8*2/3[ d e] c8*2/3-.( d e)",
        "C3 Eighth*2/3 [, D3 Eighth*2/3, E3 Eighth*2/3 ], C3 Eighth*2/3( Staccato,"
            + " D3 Eighth*2/3, E3 Eighth*2/3)")]
    [TestCase("c4*2/3 s d", "C3 Quarter*2/3, s Quarter*2/3, D3 Quarter*2/3")]
    [TestCase("s4*2/3 d4", "s Quarter*2/3, D3 Quarter")]
    [TestCase("c1*1/2 d | e1", "C3 Whole*1/2, D3 Whole*1/2, E3 Whole")]
    [TestCase(
        @"\tuplet 3/2 { c4*3/2 d e }",
        "C3 Quarter*3/2/3, D3 Quarter*3/2/3, E3 Quarter*3/2/3!")]
    [TestCase("c4*2/3 d e | f1", "1:22: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase("c4*0", "1:14: a length can be multiplied by 1 to 9999, not 0")]
    [TestCase(
        "c4*1/11",
        "1:14: with this * its length does not come out even: use a fraction such as 2/3 or 4/5")]
    [TestCase(
        "c128*1/3", "1:16: with this * it is too short: it lasts at least as long as a 256th")]
    [TestCase("c1*65", "1:14: with this * it is too long: at most 64 whole notes")]
    [TestCase(
        "c4*2/3*3/2", "1:17: a * is only right after a length, and only once, as in c4*2/3")]
    [TestCase("c*2/3", "1:12: a * is only right after a length, and only once, as in c4*2/3")]
    [TestCase("c4*2/3:16", "1:17: a note with a * cannot have a tremolo")]
    [TestCase(
        "r2 c1*2/3",
        "- Half, C3 Whole*2/3")]
    [TestCase("c4*2/3 d1", "C3 Quarter*2/3, D3 Whole")]
    [TestCase(
        "c2. r2*2 c4",
        "C3 Half., - Half*2/1, C3 Quarter")]
    public void LengthsWithAFactor(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Relative octaves
    // Up or down a fourth at most: a fifth up goes down a fourth instead
    [TestCase(@"\relative c' { c4 f b, g' }", "C4 Quarter, F4 Quarter, B3 Quarter, G4 Quarter")]
    [TestCase(@"\relative c { g4 }", "G2 Quarter")]
    [TestCase(@"\relative { d4 b' }", "D3 Quarter, B3 Quarter")]
    [TestCase(@"\relative { ceses4 bisis ges, }", "Cbb3 Quarter, B##2 Quarter, Gb1 Quarter")]
    // The octave marks are absolute again after it
    [TestCase(@"\relative c'' { c4 } c", "C5 Quarter, C3 Quarter")]
    // One inside another starts anew, and the outer one goes on from its own last note
    [TestCase(
        @"\relative c'' { c4 \relative { d f } b }",
        "C5 Quarter, D3 Quarter, F3 Quarter, B4 Quarter")]
    public void RelativeOctaves(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \fixed: the octave marks count from the octave of its pitch
    [TestCase(@"\fixed c' { c4 e' g, }", "C4 Quarter, E5 Quarter, G3 Quarter")]
    [TestCase(@"\fixed fis, { c4 b }", "C2 Quarter, B2 Quarter")]
    [TestCase(
        @"\fixed c' { <c e>4 \fixed c'' { c } c } c",
        "<C4 E4> Quarter, C5 Quarter, C4 Quarter, C3 Quarter")]
    // \relative does not go by it, nor does what is in it count for \relative
    [TestCase(@"\fixed c' { \relative { c4 g' } c }", "C3 Quarter, G3 Quarter, C4 Quarter")]
    [TestCase(@"\relative c' { c4 \fixed c''' { c } g }", "C4 Quarter, C6 Quarter, G3 Quarter")]
    [TestCase(@"\fixed c,' { c4 }", "1:20: a note goes up with ' or down with , but not both")]
    public void Fixed(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \transpose: as far up or down as from its first pitch to its second one
    [TestCase(
        @"\transpose c d { c4 e fis b } c",
        "D3 Quarter, F#3 Quarter, G#3 Quarter, C#4 Quarter, C3 Quarter")]
    [TestCase(@"\transpose c' a { c'4 f' }", "A3 Quarter, D4 Quarter")]
    // Moved as many semitones, but to another letter
    [TestCase(@"\transpose c cis { d4 } \transpose c des { d }", "D#3 Quarter, Eb3 Quarter")]
    [TestCase(
        @"\transpose c c' { c4 r <c e>-. }", "C4 Quarter, - Quarter, <C4 E4> Quarter Staccato")]
    // Octaves are read before the notes move
    [TestCase(
        @"\transpose c g { \relative { c4 f b } \fixed c' { c } }",
        "G3 Quarter, C4 Quarter, F#4 Quarter, G4 Quarter")]
    [TestCase(@"\fixed c' { \transpose c d { c4 } }", "D4 Quarter")]
    [TestCase(
        @"\relative c' { c4 \transpose c d { c g' } b }",
        "C4 Quarter, D3 Quarter, A4 Quarter, B3 Quarter")]
    [TestCase(@"\transpose c g \relative c' { c4 f }", "G4 Quarter, C5 Quarter")]
    [TestCase(@"\relative c' \transpose c d \fixed c'' { c4 }", "D5 Quarter")]
    // One inside another moves the notes on
    [TestCase(@"\transpose c d { \transpose c d { c4 } c }", "E3 Quarter, D3 Quarter")]
    // On the way a note may have more than two sharps, as long as it does not end with them
    [TestCase(@"\transpose cis c { \transpose c cisis { cis4 } }", "C##3 Quarter")]
    // Keys go with the notes
    [TestCase(@"c4 \transpose c ees { \key a \minor a }", "C3 Quarter, C4 Quarter in C minor")]
    // A tie holds the note on, whether it is written the same or not
    [TestCase(@"\transpose c d { c4~ } d", "D3 Quarter~, D3 Quarter")]
    [TestCase(
        @"\transpose c d { c4~ } c",
        "1:30: this ~ ties D3 to C3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"\transpose c cis { cisis4 }",
        @"1:30: \transpose gives this cisis 3 sharps, but a note has at most 2: transpose to the"
            + @" same pitch by another name, such as des for cis")]
    [TestCase(
        @"\transpose c ces { \key ceses \major c4 }",
        @"1:35: \transpose gives this ceses 3 flats, but a note has at most 2: transpose to the"
            + @" same pitch by another name, such as des for cis")]
    public void Transpose(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Mistakes in music
    // Only a and e can drop a vowel: cs is only C sharp in "english"
    [TestCase(
        "cs4",
        @"1:11: cs is not a note name in ""nederlands"", but it is one in ""english"": write"
            + @" \language ""english"" before it")]
    [TestCase("c4 cd", "1:14: 'cd'" + NotInMusic)]
    [TestCase(@"\relativec' { c4 }", @"1:11: '\relativec'" + NotInMusic)]
    [TestCase(@"\afterGraces c8 d4", @"1:11: '\afterGraces'" + NotInMusic)]
    [TestCase("c4 &d e", "1:14: '&'" + NotInMusic)]
    [TestCase("c,'4", "1:13: a note goes up with ' or down with , but not both")]
    [TestCase(
        "d3", @"1:12: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    [TestCase("d4...", "1:15: at most 2 dots, like d4..")]
    [TestCase("d4 e f |", "1:18: bar check failed: this | comes 3/4 into a 4/4 bar")]
    [TestCase("d8 |", "1:14: bar check failed: this | comes 2/16 into a 4/4 bar")]
    [TestCase("d16. |", "1:16: bar check failed: this | comes 3/32 into a 4/4 bar")]
    [TestCase("d32 |", "1:15: bar check failed: this | comes 1/32 into a 4/4 bar")]
    [TestCase("d64 d32 |", "1:19: bar check failed: this | comes 3/64 into a 4/4 bar")]
    [TestCase("d64. |", "1:16: bar check failed: this | comes 3/128 into a 4/4 bar")]
    [TestCase("d64.. |", "1:17: bar check failed: this | comes 7/256 into a 4/4 bar")]
    [TestCase("d4~", "1:13: this ~ ties to nothing: a note of the same pitch must follow")]
    [TestCase("d4~ r", "1:13: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase("d4~ d'", "1:13: this ~ ties D3 to D4: a tie needs the same pitch on both sides")]
    [TestCase(
        @"d4 \repeat unfold 2",
        @"1:29: nothing comes after this \repeat unfold 2: write what it repeats, as in"
            + @" \repeat unfold 2 { c4 d }")]
    [TestCase(@"\repeat unfold 0 { d }", "1:26: a repeat needs 1 to 9999 passes, not 0")]
    [TestCase(@"\repeat unfold 10000 { d }", "1:26: a repeat needs 1 to 9999 passes, not 10000")]
    [TestCase("d4 X", "1:14: 'X'" + NotInMusic)]
    public void MistakesInMusic(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Without braces only what comes right after it is repeated
    [TestCase(@"\repeat unfold 2 d8-. e", "D3 Eighth Staccato, D3 Eighth Staccato, E3 Eighth")]
    [TestCase(@"\repeat unfold 2 <d f>8 e", "<D3 F3> Eighth, <D3 F3> Eighth, E3 Eighth")]
    [TestCase(@"d8 \repeat unfold 2 4 e", "D3 Eighth, D3 Quarter, D3 Quarter, E3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 \repeat unfold 2 r4 e",
        "- Quarter, - Quarter, - Quarter, - Quarter, E3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 \tuplet 3/2 { d8 e f } g4",
        "D3 Eighth/3, E3 Eighth/3, F3 Eighth/3!, D3 Eighth/3, E3 Eighth/3, F3 Eighth/3!,"
            + " G3 Quarter")]
    [TestCase(
        @"\repeat volta 2 d1 \alternative { { e1 } { f1 } }",
        "|: D3 Whole, [1/2 E3 Whole ], [2/2 F3 Whole ]")]
    [TestCase(@"\repeat percent 2 d1 e", "D3 Whole, - Bar_4of4, E3 Whole")]
    public void RepeatWithoutBraces(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
