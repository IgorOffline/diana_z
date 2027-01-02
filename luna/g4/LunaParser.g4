parser grammar LunaParser;

options { tokenVocab = LunaLexer; }

// \language "english" between them has the names of notes in that language from there on
file      : ( music | score | variable | storedShape | LANGUAGE )* EOF ;

// melody = \relative c' { c4 d }, words = \lyricmode { la lo } or upper = \new Staff { c'4 d' }.
// The second event can only be the \alternative of a \repeat: the lexer ends any other before it.
// Where one of the last two is used, VariableTable.java has put what it has in its place already
variable  : VARIABLE
            ( event event? | scorePart | voice
            | ( LYRIC_MODE syllable* | FIGURE_MODE event* ) RBRACE ) ;

// What a variable such as bass = \clef bass holds; VariablePiece.java puts a _ in front of words
piece     : ( event | mark ) EOF ;

// A shape of its own for a chord, for all \new FretBoards of the file
storedShape : STORE_SHAPE ( chordMode | CHORD_START pitch+ CHORD_END ) STORED_SHAPE ;

// It may also be only for other music to use: music common { \key d \major }
music     : MUSIC name=ID LBRACE event* RBRACE ;  // music d_major_scale { d4 e fis g a b cis' }
event     : note | sameNote | chord | emptyChord | sameChord | rest | skipRest | barRest | barCheck | barline
          | tempo | keySignature | clef | timeSignature | repeat | endings | relative | fixed
          | transpose | tuplet | grace | afterGrace | breath | ottava | lineBreak
          | timeStyle | accidentalStyle | staffLook | instrument | transposition
          | nameChange | cadenza | rehearsalMark | jumpSign | startWords | endWords
          | skipLength | voices | staffChange | direction | named
          | pickup | fine | inPasses | jump | unfolded | voiceNumber | oneVoice | compressed
          | tupletSpan | beamChange | tabChange | arpeggioChange | scaled | feathered
          | emptyBars | parenthesized | pitchedTrill | crossed | headLook | after | drumMode
          | chordMode | chordStyle | tagged | filtered | retrograde | inversion | modal
          | figureEvent  // Only in figured bass, where the lexer leaves out most of the others
          | octaveCheck | headMerge | autoChange | markLook
          | partCombine | partTexts | LANGUAGE | block | joined | passing | meeting | hairpinText
          | lineText | chordLook ;
// \set crescendoText = "molto" or \set decrescendoText = \markup { \italic "morendo" }, for each \<
// or \> after it that is not a wedge, as after a \set crescendoSpanner = #'text
hairpinText : HAIRPIN_TEXT EQUALS ( STRING | markup ) ;
// \override TextSpanner.bound-details.left.text = \markup { \circle \number 2 }
lineText  : LINE_TEXT EQUALS ( STRING | markup ) ;
// \override Score.ChordName.font-size = #0 or \set Score.majorSevenSymbol = "maj7", only between
// the staves of a score: in music it gets a clear error
chordLook : CHORD_LOOK | MAJOR_SEVENTH EQUALS ( STRING | markup ) ;
// \set Staff.printPartCombineTexts = ##f: no Solo or a2 over each \partCombine after it
partTexts : PART_TEXTS ;
block     : MUSIC_LBRACE event* RBRACE ;  // { c4 { d e } f } is the same as { c4 d e f }
// \parenthesize c4; around a chord there is one pair for all of its notes
parenthesized : PARENTHESIZE ( crossed | headLook | note | sameNote | chord | sameChord | rest ) ;
// \xNote c4, or \xNote { c4 d }; \xNotesOn and the like, or several voices, in it get a clear error
crossed : CROSS
          ( parenthesized | pitchedTrill | headLook | note | sameNote | chord | sameChord | tuplet
          | body ) ;
// \hide c4 or \hide r4; an \xNote { } after it gets a clear error
headLook  : ( HIDE_HEAD | TWEAK_COLOR ) ( parenthesized | pitchedTrill | crossed | note | sameNote | chord | sameChord
          | rest ) ;
// \pitchedTrill c4\startTrillSpan es d\stopTrillSpan: a trill with an es up to the d; a second note
// with more than a pitch gets a clear error, and so does none at all
pitchedTrill : PITCHED_TRILL ( parenthesized | headLook | note | sameNote | chord | sameChord )
               trillNote? ;
trillNote : note | chord ;
// A missing length repeats the one before it, so a staff or music block starts with a length
note      : pitch octaveEquals? shown* noteLength? mark* ;
sameNote  : noteLength mark* ;  // c4 8. 16: the last note or chord again, with this length
chord     : CHORD_START chordNote+ CHORD_END noteLength? mark* ;  // <c e g>4
// <>\p c4: its signs are for what comes next; with a length it gets a clear error
emptyChord : CHORD_START CHORD_END noteLength? mark* ;
sameChord : SAME_CHORD noteLength? mark* ;  // The notes of the last <...>, with marks of its own
// <c-1 e-3 g!-5>4: each note may have a finger and a ! or ? of its own, a string such as \5, a
// \rightHandFinger 1, a \harmonic, a ~ that ties only that note, as in <c~ e>4 <c f>, a
// \laissezVibrer or \repeatTie for only that note, signs for only that note, as in <c-. e\trill>4,
// and a \parenthesize, an \xNote and a \hide in front of it, in any order; two of the same get a
// clear error
chordNote : ( PARENTHESIZE | CROSS | HIDE_HEAD | TWEAK_COLOR )* pitch octaveEquals? shown*
            ( finger | STRING_NUMBER | PLUCK | HARMONIC | TIE | OPEN_TIE_AFTER | OPEN_TIE_BEFORE
            | slurSign | noteSign | chordSign )* ;
// -. or ^\staccato; a \fermata or \downbow is for the whole chord also when it is after one note,
// but a slur as in <c( e>4 <d) f> goes from that note to that note
noteSign  : ( OVER | UNDER )? ( articulation | FERMATA | DOWN_BOW | UP_BOW | TECHNIQUE ) ;
// These can only be after the chord, and get a clear error here
chordSign : ( OVER | UNDER )? ( DYNAMIC_START? DYNAMIC | CRESCENDO | DECRESCENDO
            | HAIRPIN_WORD | TRILL_START )
          | HAIRPIN_END | TRILL_END | GLISSANDO | BEND | ARPEGGIO | BEAM_START | BEAM_END | NO_BEAM
          | PEDAL_DOWN | PEDAL_UP | tremolo | text | SLUR_LABEL ;
finger    : FINGER | THUMB ;
shown     : SHOWN | SHOWN_IN_PARENTHESES ;  // cis'!4 or cis'?4
// fis', or sn in \drummode, where a ' gets a clear error
pitch     : ( NOTE_NAME | DRUM_NAME ) octave* ;
length    : duration=( NUMBER | BREVE | LONGA ) DOT* ;  // 4, 4., 4.., \breve or \longa
// c4*2/3 is written as a quarter, but lasts two thirds of one
noteLength : length ( MULTIPLY factor=( NUMBER | FRACTION ) )? ;
octave    : OCTAVE_UP | OCTAVE_DOWN ;
octaveEquals : EQUALS octave* ;  // cis='' says that this cis is C#5, which it must be
// r4\p; slurs, ties and the other signs for notes get a clear error
rest      : REST noteLength? mark* ;
// s4\p, s1*4 for four of them in a row, or s1*3/4; not even the rest is drawn
skipRest  : SKIP_REST ( length ( MULTIPLY factor=( NUMBER | FRACTION ) )? )? mark* ;
// \skip 1*3/4, or \skip c4, where only the length of the note counts; its signs get a clear error
skipLength : SKIP_LENGTH ( length ( MULTIPLY factor=( NUMBER | FRACTION ) )?
           | note | chord | sameChord | rest | skipRest ) ;
// R1*4: a rest for one or more whole bars, however long they are
barRest   : BAR_REST ( length ( MULTIPLY factor=( NUMBER | FRACTION ) )? )? mark* ;
// After the length, in any order
mark      : slurSign | TIE | BEND | OPEN_TIE_AFTER | OPEN_TIE_BEFORE | GLISSANDO | ARPEGGIO
          | HARMONIC | DYNAMIC | CRESCENDO | DECRESCENDO | HAIRPIN_END | BEAM_START | BEAM_END
          | NO_BEAM | FERMATA | DOWN_BOW | UP_BOW | FINGER | THUMB | STRING_NUMBER | PLUCK
          | TECHNIQUE | articulation | text | sided | tremolo | HAIRPIN_WORD | PEDAL_DOWN | PEDAL_UP
          | DYNAMIC_START DYNAMIC
          | TRILL_START | TRILL_END | wordsWithLine | LINE_END | MELISMA_START | MELISMA_END
          | SLUR_LABEL  // Only in front of a slur, and else it gets a clear error
          | PLACED_REST ;  // Only right after a note and its length, and else it gets a clear error
// c4\tweak bound-details.left.text "rit." \startTextSpan; one without the other gets a clear error
// A \startTextSpan alone has the words of an \override before it, or only a line
wordsWithLine : LINE_WORDS STRING LINE_START? | LINE_START ;
// c4( d) or c4\( d\), over the notes in c4^( d); overlapping ones need labels, as in
// c4\=1( d\=2( e\=1) f\=2), where a ^ is before or after the label
slurSign  : ( SLUR_LABEL ( OVER | UNDER )? | ( OVER | UNDER ) SLUR_LABEL? )?
            ( SLUR_START | PHRASE_START )
          | SLUR_LABEL? ( SLUR_END | PHRASE_END ) ;
tremolo   : TREMOLO each=NUMBER? ;  // c4:16; without a number it gets a clear error
articulation : STACCATO | STACCATISSIMO | TENUTO | PORTATO | ACCENT | MARCATO ;
text      : ( OVER | UNDER ) ( STRING | markup ) ;  // c4^"pizz." or c4_"dolce"
// c4^\markup \bold "solo", or c4^\markup { poco \italic { a poco } }
markup    : MARKUP markupPart ;
markupCommand : MARKUP_COMMAND | MARKUP_NUMBER ;
// Signs among words: \sharp, \musicglyph "scripts.segno", \note { 4. } #1, \fret-diagram "6-x;5-3;"
markupPart : markupCommand* ( STRING | MARKUP_WORD | MARKUP_SIGN | MARKUP_GLYPH | MARKUP_NOTE
           | MARKUP_SPACE | MARKUP_DIAGRAM | MARKUP_LBRACE markupPart* RBRACE ) ;
// c4^\p has its dynamic over the notes, and c4_\fermata the sign under it
sided     : side=( OVER | UNDER ) ( FERMATA | DOWN_BOW | UP_BOW | TECHNIQUE
          | articulation | TRILL_START | wordsWithLine | DYNAMIC_START? DYNAMIC | CRESCENDO
          | DECRESCENDO | HAIRPIN_WORD ) ;
barCheck  : BAR_CHECK | BAR_NUMBER_CHECK NUMBER ;
cadenza   : CADENZA ;  // \cadenzaOn, outside of several voices
// \ottava 1, \ottava -2, or \ottava 0 to write the notes as they sound again
ottava    : OTTAVA octaves=( NUMBER | FINGER ) ;
// \stemUp, also inside a beam
direction : DIRECTION | CURVE_STYLE | HAIRPIN_STYLE | AUTO_BEAM | ARPEGGIO_SHAPE | HEAD_SHAPE
          | HIDE | SIZE | OMIT | COLOR | SHIFT | TEXT_LENGTH | FINGER_PLACE | TUPLET_LOOK
          | HEAD_STYLE | SIGN_LOOK | VOICE_SWITCH ;
lineBreak : BREAK | PAGE_BREAK | NO_BREAK | NO_PAGE_BREAK ;
// \breathe or \caesura, after a note or rest; one with marks gets a clear error
breath    : kind=( BREATHE | CAESURA ) mark* ;
barline   : BAR kind=STRING | SECTION ;  // \bar "||", also inside a bar
// \tempo 4. = 60, \tempo "Allegro" 4 = 120, or \tempo "Allegro", which is as fast as before
// Its words can be a markup, as in \tempo \markup \italic "Lento" 4 = 60
// A single word needs no quotes: CommandAlias.java makes it a STRING
tempo     : TEMPO ( ( words=STRING | markup ) speed? | speed ) ;
// 4 = 72, or 4 = 72 - 80 for anything from 72 to 80; without a space before it, -80 is a FINGER
speed     : beat=length EQUALS perMinute=NUMBER ( UNDER fastest=NUMBER | fastest=FINGER )? ;
// \mark \default is the next letter, \mark 5 an E, and \mark "Solo" has words of its own
// also with a markup, as in \mark \markup \box "A"
rehearsalMark : MARK ( DEFAULT | number=NUMBER | words=STRING | markup ) ;
// \override Score.RehearsalMark.self-alignment-X = #LEFT: the marks from here on, of all staves
markLook  : MARK_LOOK ;
// \segnoMark \default is the next one, and \segnoMark 2 the second one
jumpSign  : kind=( SEGNO | CODA ) ( DEFAULT | number=NUMBER ) ;
// Before a note or rest: \textMark "with mute", or \sectionLabel \markup \italic "Trio"
startWords : kind=( START_WORDS | SECTION_LABEL ) ( words=STRING | markup ) ;
endWords  : END_WORDS ( words=STRING | markup ) ;  // After a note or rest
// After a note or rest: a final barline, and the end of the music
fine      : FINE ;
// \volta 2 \fine or \volta 1,2 { e4 }, only at the end of a \repeat segno
inPasses  : IN_PASSES passes+=NUMBER ( OCTAVE_DOWN passes+=NUMBER )*
            ( MUSIC_LBRACE event* RBRACE | event ) ;
jump      : JUMP words=STRING ;  // After a note or rest: only words, which are not played
// Every repeat in it is written out, of any kind; one with the name of a kind gets a clear error
unfolded  : UNFOLD_REPEATS kind=( VOLTA | PERCENT | TREMOLO_REPEAT )?
            ( MUSIC_LBRACE event* RBRACE | event ) ;
// \melody plays music melody { ... }; a mark after it gets a clear error
named     : MUSIC_NAME mark* ;
// Staves played at the same time; a \language may be between them
// A \bar "|." after the staves comes at the start of the music, where no barline is drawn
score     : SCORE name=ID header? SIM_START ( LANGUAGE | scoreSetting )*
            ( scorePart ( LANGUAGE | scoreSetting )* )+ ( barline scoreSetting* )? SIM_END ;
// Also after the staves these are at the start of the music; ScoreStart.java says what can be here
scoreSetting : emptyBars | staffLook | timeStyle | accidentalStyle | markLook | lineText | chordLook
             | SIGN_LOOK ;
// \header { title = "Little Waltz" composer = "Anna Example" }
header    : HEADER ( field | looks+=FIELD_LOOK )* RBRACE ;
// Without words between quotes it gets a clear error; only the names of a \with may have a \markup
// \override StaffSymbol.line-count = #2 is only for a \with, and gets a clear error in a \header
field     : FIELD_OVERRIDE? name=( FIELD | FIELD_CONSISTS )
            ( EQUALS ( value=STRING | markup | code=( FIELD_CODE | OWN_TUNING ) )? )? ;
scorePart : staff | pianoStaff | staffGroup | chordNames | figuredBass | lyricsLine | partsTogether
          | relativeStaves ;
// << \new Staff { } \new Staff { } >> inside other << >>, which is the same as without its own; and
// { \new PianoStaff << >> }, where only one part can be in the braces
partsTogether : SIM_START ( LANGUAGE | scoreSetting )*
            ( scorePart ( LANGUAGE | scoreSetting )* )+ SIM_END
          | MUSIC_LBRACE LANGUAGE* ( scorePart LANGUAGE* )+ RBRACE ;
// \relative c' << \new Staff { c4 } \new Staff { e4 } >>: the first note of a staff is near the
// last one of the staff before it, as in one \relative for the music of both
relativeStaves : RELATIVE pitch? scorePart ;
// \new ChordNames \chordmode { c1 g:7 }, or \chords { c1 g:7 }, right before the staff that they
// are over
// \new FretBoards { <c e g c' e'>1 } has grids that show where the fingers go, at the same places;
// its \with is for its strings
chordNames : ( NEW | CONTEXT ) CHORD_NAMES groupName? body
           | ( NEW | CONTEXT ) FRET_BOARDS groupName? with? body | CHORDS chordEvent* RBRACE ;
// It may have a name, which nothing uses
groupName : EQUALS STRING | BARE_NAME ;
chordEvent : pitch length? kind=CHORD_KIND? removed=CHORD_REMOVED? bass+=CHORD_BASS* mark*
           | REST length? mark* | SKIP_REST length? mark*
           | chordStyle | tabChange | BAR_CHECK ;
// \new FiguredBass \figuremode { <6 4>4 <5+> }, or \figures { <6 4>4 <5+> }, right after the staff
// that it is under, or before the first one
figuredBass : ( ( NEW | CONTEXT ) FIGURED_BASS groupName? FIGURE_MODE | FIGURES ) event* RBRACE ;
figureEvent : FIGURES_OPEN figure* FIGURES_CLOSE noteLength? | FIGURE_LINES ;
figure      : FIGURE_LBRACKET* ( NUMBER | STRING | FIGURE_EMPTY ) figureSign* FIGURE_RBRACKET*
              figureSign* ;
figureSign  : FIGURE_ALTERATION | FIGURE_SLASH | FIGURE_BACKSLASH | FIGURE_PLUS | FIGURE_AGAIN ;
chordStyle : CHORD_STYLE ;  // \germanChords, only for the names of chords
// Staves joined by a brace
pianoStaff : ( NEW | CONTEXT ) kind=( PIANO_STAFF | GRAND_STAFF ) groupName? with?
             ( SIM_START groupStart* ( staff ( LANGUAGE | scoreSetting )* )+ SIM_END
             | MUSIC_LBRACE groupStart* SIM_START groupStart*
               ( staff ( LANGUAGE | scoreSetting )* )+ SIM_END RBRACE ) ;
// \set PianoStaff.instrumentName = "Piano", before the staves, is the same as in a \with
// The settings for the whole score can be there too
groupStart : LANGUAGE | nameChange | instrument | scoreSetting ;
// \new ChoirStaff << \new Staff { ... } \new Staff { ... } >>, joined by a bracket, also nested
staffGroup : ( NEW | CONTEXT ) kind=( STAFF_GROUP | CHOIR_STAFF ) groupName? with?
             ( SIM_START groupStart* ( scorePart ( LANGUAGE | scoreSetting )* )+ SIM_END
             | MUSIC_LBRACE groupStart* ( scorePart LANGUAGE* )+ RBRACE ) ;
// With a name, such as \new Staff = "left" { ... }, notes of other staves can go to it
// It may have one \new Voice in its braces, or several that come one after the other, as in
// voiceTurn, or several between << and >>, also with settings for all of them, as in
// \new Staff << \global \melody >>; StaffPartReader.java says what can be there
// A \new Lyrics after a voice there is the same as one right after the staff
// \new DrumStaff is the same for drums, whose names are in a \drummode { }; so is \drums { bd4 sn }
// \new RhythmicStaff shows only the rhythm of its notes, all on one line
// \new TabStaff has the frets of its notes on a line for each string
// \new Dynamics { s2\p s2\f } has only skips, whose dynamics and words are in a row of their own;
// anything else in it gets a clear error
staff     : ( ( NEW | CONTEXT ) kind=( STAFF | DRUM_STAFF | RHYTHMIC_STAFF | TAB_STAFF | DYNAMICS )
            ( EQUALS name=STRING | name=BARE_NAME )? with?
            ( named | voice | drumMode | chordMode | wrapped | partCombine | autoChange
            | unfoldedBody
            | MUSIC_LBRACE staffStart* ( voice | event* ) RBRACE
            | VOICE_TURNS staffStart* voiceTurn+ RBRACE
            | SIM_START ( staffStart | voice | event | NEXT_VOICE | lyricsLine | nullVoice )+
              SIM_END )
          | DRUMS event* RBRACE ) lyrics* ;
// One of several voices, or groups of them, that come one after the other in the braces of a staff;
// VoiceTurns.java says which braces these are
voiceTurn : voice | SIM_START voice+ SIM_END | event+ ;
staffStart : setting | tempo | timeStyle | accidentalStyle | staffLook | headMerge | instrument
          | transposition | nameChange | beamChange | tabChange | rehearsalMark
          | startWords | partTexts | markLook | arpeggioChange ;
// \new Voice = "alto" { \voiceTwo e'4 f' }, whose name is for its lyrics
// On a drum staff each is a \new DrumVoice; a \new Voice there gets a clear error, and so does a
// \new DrumVoice on another staff
voice     : ( NEW | CONTEXT ) kind=( VOICE | DRUM_VOICE | TAB_VOICE )
            ( EQUALS name=STRING | name=BARE_NAME )? body ;
// Only for a \new Lyrics \lyricsto with the same name; VoiceContext.java says where it can be
nullVoice : ( NEW | CONTEXT ) NULL_VOICE ( EQUALS name=STRING | name=BARE_NAME )? body ;
// A \context Voice = "alto" { g'4 } beside the "alto" or in another voice beside it, which plays
// with it; JoinedVoice.java says which ones these are
joined    : JOINED VOICE ( EQUALS name=STRING | name=BARE_NAME ) body ;
// c'2 \new Voice { d' } in one of the voices of a \new Staff << >>; VoiceInside.java finds these
passing   : PASSING VOICE ( EQUALS name=STRING | name=BARE_NAME )? body ;
// From here on a staff or voice waits for what is beside it, see Meeting.java
meeting   : MEETING ;
// \voiceTwo at the start of one of several \new Voice, or where there is only one voice: from there
// on it looks like the second of several, up to a \oneVoice
voiceNumber : VOICE_NUMBER ;
// \new Lyrics \lyricsto "alto" { la la }, under the staff before it, also for the voice of another
// staff or for one in << >> inside the music, but not for one that comes later; or \new Lyrics
// \lyricmode { la4 lo2 }; LyricsBrace.java makes longer forms the same. A \new Lyrics = "top" may
// also be empty, or have only skips: its syllables are then in a \context Lyrics = "top" after it,
// and are over the staff that it is right before
lyricsLine : kind=( NEW | CONTEXT ) LYRICS ( EQUALS name=STRING | name=BARE_NAME )? with?
             ( ( LYRICS_TO | LYRIC_MODE ) syllable* RBRACE | MUSIC_LBRACE event* RBRACE )? ;
// \addlyrics { Twin -- kle twin -- kle }: one for each verse, under the one before
lyrics    : ADD_LYRICS syllable* RBRACE ;
syllable  : ( SYLLABLE | STRING | markup | LYRICS_SKIP | SYLLABLE_SKIP ) SYLLABLE_LENGTH?
          | HYPHEN | EXTENDER | verseNumber | SYLLABLE_PLACE | LYRICS_BAR_CHECK
          | LYRICS_TIME | LYRICS_PARTIAL
          | LYRICS_REPEAT syllable
          | LYRICS_TAG syllable
          | LYRICS_LBRACE syllable* RBRACE ;
verseNumber : VERSE_NUMBER STRING ;
// \with { instrumentName = "Violin" shortInstrumentName = "Vln." midiInstrument = "violin" }, with
// any of them, \omit TimeSignature and the like, and \RemoveEmptyStaves, which is a FIELD too;
// those in a \header get a clear error
with      : WITH ( field | looks+=FIELD_LOOK )* RBRACE ;
setting   : clef | keySignature | timeSignature | pickup ;
headMerge : HEAD_MERGE ;  // \mergeDifferentlyHeadedOn, for all voices of the staff
staffChange : CHANGE STAFF ( EQUALS name=STRING | name=BARE_NAME ) ;  // \change Staff = "left"
// \autoChange { d'4 b }: each note goes to the staff called "up" or the one called "down" by
// itself, as it is over or under middle C, or the d' of \autoChange d' { }; a \with gets a clear
// error
autoChange : AUTO_CHANGE pitch? with* body ;
// \partCombine { c''4 e'' } { a'4 e'' }: the parts of two players, who share chords and rests; any
// other number of parts gets a clear error
partCombine : PART_COMBINE body* ;
// \clef bass or \clef "treble_8", also between events; a number without quotes gets a clear error
clef      : CLEF ( CLEF_NAME FINGER? | name=STRING ) ;
keySignature : KEY NOTE_NAME SCALE ;  // \key d \major, also between events
// \time 4/4, also at the start of a later bar; \time 2,2,3 7/8 has its bars and beams in groups
// of 2, 2 and 3 eighths, and with only the groups it gets a clear error
timeSignature : TIME ( FRACTION | groups+=NUMBER ( OCTAVE_DOWN groups+=NUMBER )* FRACTION? ) ;
// For every \time after it, in all staves, but \override Staff.TimeSignature.style is for one
timeStyle : NUMERIC_TIMES | DEFAULT_TIMES | STAFF_TIMES ;
accidentalStyle : ACCIDENTAL_STYLE ;
// \omit Staff.Clef, \once \hide Staff.BarLine, \omit Score.BarNumber, \stopStaff or \startStaff
staffLook : STAFF_LOOK | STAFF_LINES | KEEP_ALIVE ;
// \set Staff.midiInstrument = "violin", for all voices of the staff
instrument : SET_INSTRUMENT EQUALS name=STRING ;
transposition : TRANSPOSITION pitch ;  // \transposition bes, for all voices of the staff too
// \set Staff.shortInstrumentName = "Picc.", or \set PianoStaff.instrumentName = \markup { ... }
nameChange : SET_NAME EQUALS ( STRING | markup ) ;
// \set Timing.beatStructure = 3,2,2, \set beatBase = #1/8, \set subdivideBeams = ##t or
// \set beamExceptions = #'(); the first one gets a clear error with only one number
beamChange : SET_BEATS EQUALS beats+=NUMBER ( OCTAVE_DOWN beats+=NUMBER )*
           | SET_BEAT_BASE EQUALS BEAT_BASE
           | SET_DIVIDED EQUALS ON_OR_OFF
           | SET_ONLY_BY_BEAT EQUALS NO_EXCEPTIONS ;
// \set Staff.connectArpeggios = ##t, for all voices of the staff
arpeggioChange : JOINED_ARPEGGIOS ;
// \set TabStaff.minimumFret = #5, for all voices of the staff
tabChange : SET_LOWEST_FRET EQUALS value=( FRET | NUMBER ) | SET_NO_OPEN EQUALS value=ON_OR_OFF
          | FULL_TAB | SHAPES ;
// \partial 4 or \partial 8*3, also between two events
pickup    : ( PARTIAL | BAR_PLACE ) length ( MULTIPLY factor=( NUMBER | FRACTION ) )?
          | BAR_MOMENT MOMENT ;
// Each note in the octave nearest the one before
relative  : RELATIVE pitch? body ;
// \fixed c' { c4 }: a note without ' or , is in the octave of this one, so here c is C4
fixed     : FIXED pitch body ;
// \transpose c d { ... }: everything, keys too, goes up or down as far as it is from c to d
transpose : TRANSPOSE from=pitch to=pitch body ;
// \tag "part" c4, or \tag "part","score" { c4 d }: all of it is played where nothing leaves it out;
// a sign after it, as in c4 \tag "part" \p, gets a clear error
tagged    : TAG tagNames ( MUSIC_LBRACE event* RBRACE | event | mark ) ;
tagNames  : STRING ( OCTAVE_DOWN STRING )* | TAG_LIST ;
// \keepWithTag "part" { ... } leaves out what has only other tags, and \removeWithTag "part" what
// has this one
filtered  : kind=( KEEP_TAG | REMOVE_TAG ) tagNames body ;
// \retrograde { c4 d8 } is d8 c4
retrograde : RETROGRADE body ;
// \inversion c' d' { ... }: as far as a note is over the c', it is under the d' then
inversion : INVERSION around=pitch to=pitch body ;
// \modalTranspose c d { c d e f g a b } { ... }: each note goes as many places up or down in the
// scale as it is from c to d; \modalInversion turns them around in it. A length in the scale gets a
// clear error
modal     : kind=( MODAL_TRANSPOSE | MODAL_INVERSION ) from=pitch to=pitch
            MUSIC_LBRACE scaleNote+ RBRACE body ;
scaleNote : pitch noteLength? ;
octaveCheck : OCTAVE_CHECK pitch ;  // \octaveCheck c', only in a \relative
// \transpose c d \relative { ... } needs no braces of its own
body      : MUSIC_LBRACE event* RBRACE | named | drumMode | chordMode | wrapped | voices
          | unfoldedBody | voiceTurns ;
// In \new Staff \relative c' { \new Voice { c4 } \new Voice { e4 } }, the same as voiceTurn
voiceTurns : VOICE_TURNS voiceTurn+ RBRACE ;
// \unfoldRepeats \relative c' { ... }: all repeats in it are written out
unfoldedBody : UNFOLD_REPEATS kind=( VOLTA | PERCENT | TREMOLO_REPEAT )? body ;
// All that has music of its own in another \relative, for example, without braces around it
wrapped   : relative | fixed | transpose | compressed | filtered | retrograde | inversion | modal ;
// \drummode { bd4 sn <hh bd> }: here names are those of drums, and pitches get a clear error
drumMode  : DRUM_MODE event* RBRACE ;
// \chordmode { c2 g:7 }: here the chords are written as notes, without their names
chordMode : CHORD_MODE chordEvent* RBRACE ;
// \compressMMRests { R1*8 c1 }, or \compressMMRests R1*8
compressed : COMPRESS ( body | barRest ) ;
emptyBars : EMPTY_BARS ;
// << { c'4 d' } \\ { e4 f } >>: two, three or four voices on one staff, played at the same time
// In << { \voiceOne c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice the voice from before the <<
// goes on in the first braces, and after the >>; it also ends a \voiceTwo outside of several voices
// In << { d'1 e' } \new Staff { g'1 a' } >> the music goes on in the first braces, and the other
// staff is only there for as long as its own music
// << { \key d \major s1 } { d'2 e' } >> is only one voice, and what is between the skips is for all
// << e'4 g' >> is a chord of the voice that is there, and << e'4 \\ c' >> has two voices
// In << \key d \major \new Voice { c''4 } \new Voice { e'4 } >> the key is for the whole staff
voices    : SIM_START ( ( voicePart | NEXT_VOICE )+
            | besideVoice* voice besideVoice*  // Gets a clear error
            | besideVoice* ( body | voice ) besideVoice* voice ( besideVoice | voice )*
            | voice+ body  // Only inside one of several voices, as in << \new Voice { e4 } { c'4 } >>
            | body staff+ ) SIM_END ;
voicePart : body | event ;
besideVoice : staffStart | direction ;  // One that is only for a voice gets a clear error
oneVoice  : ONE_VOICE ;
// Played `times` times in a row; unfold writes it out as often, volta has repeat signs, and segno
// has a segno sign, D.S. and codas instead; one may be inside another, but not in or around a
// segno; after the first pass, percent has only a sign for each other one: a percent sign or
// slashes; \repeat unfold 4 c8 needs no braces, as only what comes right after it is repeated
repeat    : REPEAT kind=( UNFOLD | VOLTA | SEGNO_REPEAT | PERCENT ) times=NUMBER
            ( MUSIC_LBRACE event* RBRACE | named | event )
          | REPEAT kind=TREMOLO_REPEAT times=NUMBER  // \repeat tremolo 4 { c16 e } alternates
            ( MUSIC_LBRACE event* RBRACE | named | note | chord ) ;
// \alternative { { d4 } { e4 } }: a first and a second ending, right after a repeat or last in it
// \alternative { \volta 1,3 { d4 } \volta 2 { e4 } }: the first one is played in the third pass too
endings   : ALTERNATIVE MUSIC_LBRACE ending* RBRACE ;
ending    : ( IN_PASSES passes+=NUMBER ( OCTAVE_DOWN passes+=NUMBER )* )?
            ( MUSIC_LBRACE event* RBRACE | named ) ;
// \tuplet 3/2 { c8 d e }: three notes in the time of two; \tuplet 5/4 has five in that of four
// \tuplet 3/2 4 { c8 d e f g a } starts a new one every quarter
// Another tuplet may be inside, and several voices too
// \times 2/3 { c8 d e } is the same triplet, but a length after its fraction gets a clear error
tuplet    : ( TUPLET | TIMES ) FRACTION span=length? ( MUSIC_LBRACE event* RBRACE | named ) ;
// \scaleDurations 2/3 { c4 d }, the same as c4*2/3 d
scaled    : SCALED factor=( NUMBER | FRACTION ) body ;
// \featherDurations 2/1 { c16[ d e f] }, with only notes and rests in it
feathered : FEATHERED factor=( NUMBER | FRACTION ) body ;
// \tupletSpan 4, or \tupletSpan \default for each \tuplet to be only one again
tupletSpan : TUPLET_SPAN ( length | DEFAULT ) ;
// \grace d8 c4
grace     : GRACE graceNotes ;
// \after 8 \f c4, or \after 8 \< \after 4. \! c2; one without a length, with no sign or several of
// them, or in front of anything but one note, chord or rest gets a clear error
after     : AFTER noteLength? mark*
            ( after | afterGrace | crossed | headLook | parenthesized | pitchedTrill | note | sameNote
            | chord | sameChord | rest | skipRest | barRest | body | tuplet | grace | repeat
            | voices ) ;
// \afterGrace c2 { d16 e }, or \afterGrace 15/16 c2 { d16 e }; a rest, a length alone or a fraction
// below 3/4 gets a clear error
afterGrace : AFTER_GRACE FRACTION?
            ( after | crossed | headLook | parenthesized | pitchedTrill | note | sameNote | chord
            | sameChord | rest | skipRest | barRest ) graceNotes ;
graceNotes : crossed | headLook | parenthesized | pitchedTrill | note | sameNote | chord | sameChord
           | skipRest
           | MUSIC_LBRACE event* RBRACE | named ;
