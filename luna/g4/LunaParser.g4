parser grammar LunaParser;

options { tokenVocab = LunaLexer; }

file      : ( music | score )* EOF ;

// It may also be only for other music to use: music common { \key d \major }
music     : MUSIC name=ID LBRACE event* RBRACE ;  // music d_major_scale { d4 e fis g a b cis' }
event     : note | sameNote | chord | sameChord | rest | skipRest | barRest | barCheck | barline
          | tempo | keySignature | clef | timeSignature | repeat | endings | relative | fixed
          | transpose | tuplet | grace | afterGrace | breath | ottava | lineBreak
          | timeStyle | accidentalStyle | cadenza | rehearsalMark | jumpSign | startWords | endWords
          | skipLength | voices | staffChange | direction | named
          | pickup | fine | inPasses | voiceNumber | oneVoice | compressed | emptyBars
          | parenthesized ;
// \parenthesize c4; around a chord there is one pair for all of its notes
parenthesized : PARENTHESIZE ( note | sameNote | chord | sameChord | rest ) ;
// A missing length repeats the one before it, so a staff or music block starts with a length
note      : pitch shown* length? mark* ;
sameNote  : length mark* ;  // c4 8. 16: the last note or chord again, with this length
chord     : CHORD_START chordNote+ CHORD_END length? mark* ;  // <c e g>4
sameChord : SAME_CHORD length? mark* ;  // The notes of the last <...>, with marks of its own
// <c-1 e-3 g!-5>4: each note may have a finger and a ! or ? of its own, a string
// such as \5, a \rightHandFinger 1, a \harmonic, and a \parenthesize in front of it
chordNote : PARENTHESIZE? pitch shown* ( finger | STRING_NUMBER | PLUCK | HARMONIC )* ;
finger    : FINGER | THUMB ;
shown     : SHOWN | SHOWN_IN_PARENTHESES ;  // cis'!4 or cis'?4
pitch     : NOTE_NAME octave* ;  // fis'
length    : duration=( NUMBER | BREVE ) DOT* ;  // 4, 4., 4.. or \breve
octave    : OCTAVE_UP | OCTAVE_DOWN ;
// r4\p; slurs, ties and the other signs for notes get a clear error
rest      : REST length? mark* ;
// s4\p, s1*4 for four of them in a row, or s1*3/4; not even the rest is drawn
skipRest  : SKIP_REST ( length ( MULTIPLY factor=( NUMBER | FRACTION ) )? )? mark* ;
skipLength : SKIP_LENGTH length ( MULTIPLY factor=( NUMBER | FRACTION ) )? ;  // \skip 1*3/4
// R1*4: a rest for one or more whole bars, however long they are
barRest   : BAR_REST ( length ( MULTIPLY factor=( NUMBER | FRACTION ) )? )? mark* ;
// After the length, in any order
mark      : TIE | BEND | OPEN_TIE_AFTER | OPEN_TIE_BEFORE | GLISSANDO | ARPEGGIO | HARMONIC | SLUR_START
          | SLUR_END | DYNAMIC | CRESCENDO | DECRESCENDO | HAIRPIN_END | BEAM_START | BEAM_END
          | NO_BEAM | FERMATA | DOWN_BOW | UP_BOW | FINGER | THUMB | STRING_NUMBER | PLUCK
          | TECHNIQUE | articulation | text | sided | tremolo | HAIRPIN_WORD | PEDAL_DOWN | PEDAL_UP | PHRASE_START | PHRASE_END
          | TRILL_START | TRILL_END | wordsWithLine | LINE_END
          | PLACED_REST ;  // Only right after a note and its length, and else it gets a clear error
// c4\tweak bound-details.left.text "rit." \startTextSpan; with only one of the two it gets a clear
// error
wordsWithLine : LINE_WORDS STRING LINE_START? | LINE_START ;
tremolo   : TREMOLO each=NUMBER? ;  // c4:16; without a number it gets a clear error
articulation : STACCATO | STACCATISSIMO | TENUTO | PORTATO | ACCENT | MARCATO ;
text      : ( OVER | UNDER ) ( STRING | markup ) ;  // c4^"pizz." or c4_"dolce"
// c4^\markup \bold "solo", or c4^\markup { poco \italic { a poco } }
markup    : MARKUP_WORDS | MARKUP_START markupPart* RBRACE ;
markupPart : MARKUP_COMMAND* ( STRING | MARKUP_WORD | MARKUP_LBRACE markupPart* RBRACE ) ;
// c4^( has its slur over the notes, c4^\p its dynamic, and c4_\fermata the sign under it
sided     : side=( OVER | UNDER ) ( SLUR_START | FERMATA | DOWN_BOW | UP_BOW | TECHNIQUE
          | articulation | PHRASE_START | TRILL_START | wordsWithLine | DYNAMIC | CRESCENDO
          | DECRESCENDO | HAIRPIN_WORD ) ;
barCheck  : BAR_CHECK ;
// \ottava 1, \ottava -2, or \ottava 0 to write the notes as they sound again
cadenza   : CADENZA ;  // \cadenzaOn, outside of several voices
ottava    : OTTAVA octaves=( NUMBER | FINGER ) ;
direction : DIRECTION | AUTO_BEAM | ARPEGGIO_SHAPE | HEAD_SHAPE | HIDE ;  // \stemUp, also inside a beam
lineBreak : BREAK | PAGE_BREAK ;
// \breathe or \caesura, after a note or rest; one with marks gets a clear error
breath    : kind=( BREATHE | CAESURA ) mark* ;
barline   : BAR kind=STRING | SECTION ;  // \bar "||", also inside a bar
// \tempo 4. = 60, \tempo "Allegro" 4 = 120, or \tempo "Allegro", which is as fast as before
tempo     : TEMPO ( words=STRING speed? | speed ) ;
// 4 = 72, or 4 = 72 - 80 for anything from 72 to 80; without a space before it, -80 is a FINGER
speed     : beat=length EQUALS perMinute=NUMBER ( UNDER fastest=NUMBER | fastest=FINGER )? ;
// \mark \default is the next letter, \mark 5 an E, and \mark "Solo" has words of its own
rehearsalMark : MARK ( DEFAULT | number=NUMBER | words=STRING ) ;
// \segnoMark \default is the next one, and \segnoMark 2 the second one
jumpSign  : kind=( SEGNO | CODA ) ( DEFAULT | number=NUMBER ) ;
startWords : kind=( START_WORDS | SECTION_LABEL ) words=STRING ;  // Before a note or rest
endWords  : END_WORDS words=STRING ;  // After a note or rest
// After a note or rest: a final barline, and the end of the music
fine      : FINE ;
// \volta 2 \fine or \volta 1,2 { e4 }, only at the end of a \repeat segno
inPasses  : IN_PASSES passes+=NUMBER ( OCTAVE_DOWN passes+=NUMBER )*
            ( MUSIC_LBRACE event* RBRACE | event ) ;
// \melody plays music melody { ... }; a mark after it gets a clear error
named     : MUSIC_NAME mark* ;
score     : SCORE name=ID header? SIM_START scorePart+ SIM_END ;  // staves played at the same time
header    : HEADER field* RBRACE ;  // \header { title = "Little Waltz" composer = "Anna Example" }
// Without words between quotes it gets a clear error
field     : name=FIELD ( EQUALS value=STRING? )? ;
scorePart : staff | pianoStaff | staffGroup | chordNames | lyricsLine ;
// \new ChordNames \chordmode { c1 g:7 }, or \chords { c1 g:7 }, right before the staff that they
// are over
chordNames : ( NEW CHORD_NAMES CHORD_MODE | CHORDS ) chordEvent* RBRACE ;
chordEvent : pitch length? kind=CHORD_KIND? bass=CHORD_BASS? | REST length? | SKIP_REST length?
           | BAR_CHECK ;
pianoStaff : NEW ( PIANO_STAFF | GRAND_STAFF ) with? SIM_START staff+ SIM_END ;  // joined by a brace
// \new ChoirStaff << \new Staff { ... } \new Staff { ... } >>, joined by a bracket; one inside
// another gets a clear error
staffGroup : NEW kind=( STAFF_GROUP | CHOIR_STAFF ) with? SIM_START scorePart+ SIM_END ;
// With a name, such as \new Staff = "left" { ... }, notes of other staves can go to it
// It may have one \new Voice in its braces, or several between << and >>
staff     : NEW STAFF ( EQUALS name=STRING )? with?
            ( named | voice
            | MUSIC_LBRACE staffStart* ( voice | event* ) RBRACE
            | SIM_START staffStart* voice+ SIM_END ) lyrics* ;
staffStart : setting | tempo | timeStyle | accidentalStyle | rehearsalMark | startWords ;
// \new Voice = "alto" { \voiceTwo e'4 f' }, whose name is for its lyrics
voice     : NEW VOICE ( EQUALS name=STRING )? body ;
voiceNumber : VOICE_NUMBER ;  // Only at the start of one of several \new Voice
// \new Lyrics \lyricsto "alto" { la la }, right after the staff with that voice
lyricsLine : NEW LYRICS LYRICS_TO syllable* RBRACE ;
// \addlyrics { Twin -- kle twin -- kle }: one for each verse, under the one before
lyrics    : ADD_LYRICS syllable* RBRACE ;
syllable  : SYLLABLE | STRING | LYRICS_SKIP | HYPHEN | EXTENDER | verseNumber ;
verseNumber : VERSE_NUMBER STRING ;
// \with { instrumentName = "Violin" shortInstrumentName = "Vln." }, with either or both
with      : WITH field* RBRACE ;
setting   : clef | keySignature | timeSignature | pickup ;
staffChange : CHANGE STAFF EQUALS name=STRING ;  // \change Staff = "left"
// \clef bass or \clef "treble_8", also between events; a number without quotes gets a clear error
clef      : CLEF ( CLEF_NAME FINGER? | name=STRING ) ;
keySignature : KEY NOTE_NAME SCALE ;  // \key d \major, also between events
// \time 4/4, also at the start of a later bar; \time 2,2,3 7/8 has its bars and beams in groups
// of 2, 2 and 3 eighths, and with only the groups it gets a clear error
timeSignature : TIME ( FRACTION | groups+=NUMBER ( OCTAVE_DOWN groups+=NUMBER )* FRACTION? ) ;
timeStyle : NUMERIC_TIMES | DEFAULT_TIMES ;  // For every \time after it, in all staves
accidentalStyle : ACCIDENTAL_STYLE ;
pickup    : PARTIAL length ;  // \partial 4, also between two events
// Each note in the octave nearest the one before
relative  : RELATIVE pitch? body ;
// \fixed c' { c4 }: a note without ' or , is in the octave of this one, so here c is C4
fixed     : FIXED pitch body ;
// \transpose c d { ... }: everything, keys too, goes up or down as far as it is from c to d
transpose : TRANSPOSE from=pitch to=pitch body ;
// \transpose c d \relative { ... } needs no braces of its own
body      : MUSIC_LBRACE event* RBRACE | relative | fixed | transpose | named | compressed ;
// \compressMMRests { R1*8 c1 }, or \compressMMRests R1*8
compressed : COMPRESS ( body | barRest ) ;
emptyBars : EMPTY_BARS ;
// << { c'4 d' } \\ { e4 f } >>: two, three or four voices on one staff, played at the same time
// In << { \voiceOne c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice the voice from before the <<
// goes on in the first braces, and after the >>
voices    : SIM_START ( body ( NEXT_VOICE body )* | body voice+ | voice voice+ ) SIM_END ;
oneVoice  : ONE_VOICE ;
// Played `times` times in a row; unfold writes it out as often, volta has repeat signs, and segno
// has a segno sign, D.S. and codas instead; one may be inside another, but not in or around a
// segno; after the first pass, percent has only a sign for each other one: a percent sign or
// slashes
repeat    : REPEAT kind=( UNFOLD | VOLTA | SEGNO_REPEAT | PERCENT ) times=NUMBER
            ( MUSIC_LBRACE event* RBRACE | named )
          | REPEAT kind=TREMOLO_REPEAT times=NUMBER  // \repeat tremolo 4 { c16 e } goes to and fro
            ( MUSIC_LBRACE event* RBRACE | named | note | chord ) ;
// \alternative { { d4 } { e4 } }: a first and a second ending, right after a repeat or last in it
endings   : ALTERNATIVE MUSIC_LBRACE ending* RBRACE ;
ending    : MUSIC_LBRACE event* RBRACE | named ;
// \tuplet 3/2 { c8 d e }: three notes in the time of two; \tuplet 5/4 has five in that of four
// \tuplet 3/2 4 { c8 d e f g a } starts a new one every quarter
// Another tuplet may be inside, and several voices too
tuplet    : TUPLET FRACTION span=length? ( MUSIC_LBRACE event* RBRACE | named ) ;
// \grace d8 c4
grace     : GRACE graceNotes ;
// \afterGrace c2 { d16 e }; a rest, a length alone or a fraction in front of them gets a clear
// error
afterGrace : AFTER_GRACE FRACTION? ( parenthesized | note | sameNote | chord | sameChord | rest | skipRest
          | barRest ) graceNotes ;
graceNotes : parenthesized | note | sameNote | chord | sameChord | MUSIC_LBRACE event* RBRACE | named ;
