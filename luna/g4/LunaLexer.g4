lexer grammar LunaLexer;

// What \set Staff.printPartCombineTexts = ##f, \override TupletBracket.bracket-visibility = ##f,
// \override NoteHead.style = #'cross, \override TextScript.extra-offset = #'(1 . 0), \override
// Score.RehearsalMark.self-alignment-X = #LEFT and the #'(a b) of a \tag #'(a b) become
tokens { SIMULTANEOUS, STAFF_TIMES, PART_TEXTS, TUPLET_LOOK, HEAD_STYLE, SIGN_LOOK, MARK_LOOK,
         TAG_LIST, JOINED, VOICE_TURNS, MEETING, PASSING, CHORD_LOOK }

// A .luna file holds music: `music name { ... }` blocks and `score name << ... >>` scores
MUSIC       : 'music' ;
SCORE       : 'score' ;
LBRACE      : '{' -> pushMode(MUSIC_MODE) ;  // music d_major_scale { d4 e fis ... }
SIM_START   : '<<' -> pushMode(MUSIC_MODE) ;  // score minuet << \new Staff { ... } >>

// score waltz \header { title = "Little Waltz" composer = "Anna Example" } << ... >>
HEADER      : '\\header' [ \t\r\n]* '{' -> pushMode(FIELDS_MODE) ;

// \language "english": the names of notes from here on, as in NoteName.java
LANGUAGE    : LANGUAGE_NAME ;
fragment LANGUAGE_NAME : '\\language' ( [ \t\r\n]* '"' ~["\\\r\n]* '"' )? ;

// \storePredefinedDiagram #default-fret-table \chordmode { c:7 } #guitar-tuning
// "x;3-3;2-2;3-4;1-1;o;": how all \new FretBoards show this chord
STORE_SHAPE : '\\storePredefinedDiagram' ( [ \t\r\n]* '#default-fret-table' )?
              -> pushMode(STORED_SHAPE_MODE) ;

// melody = { c'4 d' }: from here on \melody is this music. VariableTable.java checks its name
VARIABLE : ANY_NAME [ \t\r\n]* '=' -> pushMode(VALUE_MODE) ;
// title = "Waltz", or one command up to the end of its line, such as bass = \clef bass;
// VariablePiece.java reads what is after the =
VARIABLE_PIECE : ANY_NAME [ \t\r\n]* '=' [ \t\r\n]*
                 ( [-_^]? [ \t]* '#'? '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"'
                 | [-_^]? '\\' PIECE_COMMAND ~[a-zA-Z\r\n] ~[\r\n]* | LOUDNESS_WORDS ) ;
fragment ANY_NAME : [a-zA-Z_] [a-zA-Z0-9_-]* ;
fragment PIECE_COMMAND : 'clef' | 'key' | 'time' | 'tempo' | 'partial' | 'bar' | 'mark'
                | 'segnoMark' | 'codaMark' | 'textMark' | 'textEndMark' | 'sectionLabel' | 'jump'
                | 'ottava' | 'set' | 'unset' | 'once' | 'undo' | 'override' | 'revert' | 'omit'
                | 'hide' | 'tweak' | 'accidentalStyle' | 'transposition' | 'rightHandFinger' ;
// After the first braces of one, as in tune = \new Staff { c'4 } \addlyrics { la }
VARIABLE_LYRICS       : '\\addlyrics' [ \t\r\n]* '{' -> type(ADD_LYRICS), pushMode(LYRICS_MODE) ;
VARIABLE_LYRICS_NAMED : '\\addlyrics' -> type(ADD_LYRICS_NAMED), pushMode(VALUE_MODE) ;
VARIABLE_ENDINGS      : '\\alternative' -> type(ALTERNATIVE), pushMode(VALUE_MODE) ;
ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;

// Comments: % to the end of the line, or %{ ... %}, which ends at the first %}
LINE_COMMENT     : LINE -> skip ;
BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
UNCLOSED_COMMENT : OPEN_BLOCK '%'* ;  // LunaError.java refuses it
fragment LINE       : '%' ( ~[{\r\n] ~[\r\n]* )? ;
fragment OPEN_BLOCK : '%{' ( ~'%' | '%'+ ~[%}] )* ;  // up to its first %}

// Inside { ... } of music: notes, absolute octaves (d = D3, d' = D4) unless \relative or \fixed
mode MUSIC_MODE;

RBRACE      : '}' -> popMode ;
SIM_END     : '>>' -> popMode ;
// << { c'4 } \\ { e4 } >> inside music: two voices on one staff
VOICES_START : '<<' -> type(SIM_START), pushMode(MUSIC_MODE) ;
NEXT_VOICE  : '\\\\' ;
MUSIC_LBRACE: '{' -> pushMode(MUSIC_MODE) ;  // \repeat unfold 12 { ... } nests inside music
// \sequential { c4 d } is { c4 d }, and \simultaneous { c4 e } is << c4 e >>
MUSIC_SEQUENTIAL   : IN_A_ROW -> type(MUSIC_LBRACE), pushMode(MUSIC_MODE) ;
MUSIC_SIMULTANEOUS : AT_ONE_TIME -> type(SIMULTANEOUS), pushMode(MUSIC_MODE) ;
fragment IN_A_ROW    : '\\sequential' [ \t\r\n]* '{' ;
fragment AT_ONE_TIME : '\\simultaneous' [ \t\r\n]* '{' ;
MUSIC_LANGUAGE : LANGUAGE_NAME -> type(LANGUAGE) ;  // Also between notes
REPEAT      : '\\repeat' ;
UNFOLD      : 'unfold' ;
VOLTA       : 'volta' ;
SEGNO_REPEAT : 'segno' ;
PERCENT     : 'percent' ;
TREMOLO_REPEAT : 'tremolo' ;
ALTERNATIVE : '\\alternative' ;
RELATIVE    : '\\relative' ;
FIXED       : '\\fixed' ;
TRANSPOSE   : '\\transpose' ;
TAG         : '\\tag' ;
KEEP_TAG    : '\\keepWithTag' ;
REMOVE_TAG  : '\\removeWithTag' ;
AUTO_CHANGE : '\\autoChange' ;  // Notes that choose their staff by themselves
// Two parts on one staff, with one stem where they can share it; those with a choice, such as
// \partCombineApart, get a clear error
PART_COMBINE : '\\partCombine'
               ( 'Up' | 'Down' | 'Apart' | 'Chords' | 'Unisono' | 'SoloI' | 'SoloII'
               | 'Automatic' )? ;
RETROGRADE  : '\\retrograde' ;  // The same music from its end to its start
INVERSION   : '\\inversion' ;  // What goes up goes down, as far as it went up
MODAL_TRANSPOSE : '\\modalTranspose' ;  // Up or down by the notes of a scale
MODAL_INVERSION : '\\modalInversion' ;
OCTAVE_CHECK : '\\octaveCheck' ;  // Which octave the notes in a \relative have reached
NEW         : '\\new' ;
STAFF       : 'Staff' ;
// \new DrumStaff \drummode { bd4 sn hh cymc }, or \drums { bd4 sn hh cymc }: a staff for drums,
// which have names instead of pitches
DRUM_STAFF  : 'DrumStaff' ;
RHYTHMIC_STAFF : 'RhythmicStaff' ;  // One line, where only the rhythm of the notes can be seen
// \new Dynamics { s2\p s2\f }: a row of dynamics and words between two staves, for both of them
DYNAMICS    : 'Dynamics' ;
// \new TabStaff { c4 e g c' }: a line for each string of a guitar, and the frets on them
TAB_STAFF   : 'TabStaff' ;
TAB_VOICE   : 'TabVoice' ;  // One of several voices on such a staff
DRUM_VOICE  : 'DrumVoice' ;  // The same on a drum staff
DRUM_MODE   : '\\drummode' [ \t\r\n]* '{' -> pushMode(MUSIC_MODE) ;
DRUMS       : '\\drums' [ \t\r\n]* '{' -> pushMode(MUSIC_MODE) ;
// \new Staff \with { instrumentName = "Violin" } { ... }
WITH        : '\\with' [ \t\r\n]* '{' -> pushMode(FIELDS_MODE) ;
// \new Staff { c'4 d } \addlyrics { Hel -- lo }: the words that are sung, one syllable a note
ADD_LYRICS  : '\\addlyrics' [ \t\r\n]* '{' -> pushMode(LYRICS_MODE) ;
VOICE       : 'Voice' ;
// \new NullVoice = "words" { e'4 }: notes that are neither drawn nor heard, only for lyrics
NULL_VOICE  : 'NullVoice' ;
LYRICS      : 'Lyrics' ;
// \new Lyrics \lyricmode { la4 lo2 }: here each syllable has a length of its own, and no voice
LYRIC_MODE  : '\\lyricmode' [ \t\r\n]* '{' -> pushMode(LYRICS_MODE) ;
// \lyrics { la4 lo2 } is the same, which LyricsBrace.java writes out before the parser
LYRICS_START : '\\lyrics' [ \t\r\n]* '{' -> pushMode(LYRICS_MODE) ;
// \context Staff is the same as \new Staff, unless there is such a staff already, which
// ContextCheck.java refuses; only \context Lyrics = "top" \lyricsto "alto" { la } may go on with
// what is there, and has the syllables of a \new Lyrics = "top" before it
CONTEXT     : '\\context' ;
LYRICS_TO   : '\\lyricsto' [ \t\r\n]* ( '"' ~["\\\r\n]* '"' | PLAIN_NAME )
              [ \t\r\n]* '{' -> pushMode(LYRICS_MODE) ;
// \lyricsto "alto" \words and \addlyrics \words, for words = \lyricmode { la }; VariableTable.java
// makes them the same as those with braces
LYRICS_TO_NAMED : '\\lyricsto' [ \t\r\n]* ( '"' ~["\\\r\n]* '"' | PLAIN_NAME ) ;
ADD_LYRICS_NAMED : '\\addlyrics' ;
// The first of several voices has its stems up, the second one down, and so on
VOICE_NUMBER : '\\voice' ( 'One' | 'Two' | 'Three' | 'Four' ) ;
// \change Staff = "left": the notes from here on are on the staff \new Staff = "left" { ... }
CHANGE      : '\\change' ;
// \set Staff.midiInstrument = "violin": what the staff sounds like from here on
// \set PianoStaff.midiInstrument is before the staves of a piano, for all of them
SET_INSTRUMENT : '\\set' [ \t\r\n]+
              ( 'Staff' | 'PianoStaff' | 'GrandStaff' | 'StaffGroup' | 'ChoirStaff' )
              [ \t\r\n]* '.' [ \t\r\n]* 'midiInstrument' ;
// \set autoBeaming = ##f and \set Staff.printPartCombineTexts = ##f; CommandAlias.java makes the
// first an AUTO_BEAM and the second a PART_TEXTS, and an EMPTY_BARS of \set Score.skipBars = ##t
SET_SWITCH  : '\\set' [ \t\r\n]+ ( [a-zA-Z]+ [ \t\r\n]* '.' [ \t\r\n]* )?
              ( 'autoBeaming' | 'printPartCombineTexts' | 'skipBars' ) [ \t\r\n]* '=' [ \t\r\n]*
              '##' [tf] ;
// \set Score.rehearsalMarkFormatter = #format-mark-box-letters: the marks from here on are boxed
// \set Staff.pedalSustainStyle = #'mixed: a Ped. and a line from here on
MARK_FORMAT : ( ( '\\once' [ \t\r\n]* )? '\\set' | '\\unset' ) [ \t\r\n]+
              ( [a-zA-Z]+ [ \t\r\n]* '.' [ \t\r\n]* )?
              ( 'rehearsalMarkFormatter' | 'pedalSustainStyle' )
              ( [ \t\r\n]* '=' [ \t\r\n]* '#'? '\''? [a-zA-Z\-]* )? -> type(MARK_LOOK) ;
// \set fingeringOrientations = #'(left): from here on the fingers in a chord are beside its heads;
// the same for its strings and for the fingers that pluck them, up to an \unset
FINGER_PLACE : ( '\\once' [ \t\r\n]* )? '\\set' [ \t\r\n]+ FINGER_SIGN [ \t\r\n]* '=' [ \t\r\n]*
               '#'? '#\'(' ~[(){}"%]* ')'
             | '\\unset' [ \t\r\n]+ FINGER_SIGN ;
fragment FINGER_SIGN : ( [a-zA-Z]+ [ \t\r\n]* '.' [ \t\r\n]* )?
              ( 'fingeringOrientations' | 'stringNumberOrientations' | 'strokeFingerOrientations' ) ;
// \set doubleSlurs = ##t: each slur that starts from here on is over and under the notes
// \set suggestAccidentals = ##t: accidentals are over the staff, as those that an editor adds
VOICE_SWITCH : ( '\\once' [ \t\r\n]* )? '\\set' [ \t\r\n]+ SWITCH_OWNER? VOICE_SWITCH_NAME
               SWITCH_VALUE
             | '\\unset' [ \t\r\n]+ SWITCH_OWNER? VOICE_SWITCH_NAME ;
fragment VOICE_SWITCH_NAME : 'doubleSlurs' | 'suggestAccidentals' ;
// \set Staff.connectArpeggios = ##t: one long line for the arpeggios of several voices
JOINED_ARPEGGIOS : ( '\\once' [ \t\r\n]* )? '\\set' [ \t\r\n]+ SWITCH_OWNER? 'connectArpeggios'
               SWITCH_VALUE
             | '\\unset' [ \t\r\n]+ SWITCH_OWNER? 'connectArpeggios' ;
fragment SWITCH_OWNER : [a-zA-Z]+ [ \t\r\n]* '.' [ \t\r\n]* ;
fragment SWITCH_VALUE : [ \t\r\n]* '=' [ \t\r\n]* '##' [tf] ;
// \set Staff.shortInstrumentName = "Picc.": another name in front of the lines that start from here
// on, of the staff or of a piano or group around it; LunaError.java refuses any other \set
SET_NAME    : '\\set' [ \t\r\n]+
              ( 'Staff' | 'DrumStaff' | 'RhythmicStaff' | 'TabStaff' | 'PianoStaff' | 'GrandStaff'
              | 'StaffGroup' | 'ChoirStaff' )
              [ \t\r\n]* '.' [ \t\r\n]* ( 'instrumentName' | 'shortInstrumentName' ) ;
// \set Timing.beatStructure = 3,2,2: beams go over so many beats from here, up to the next \time;
// for one staff with Staff, and for one voice without a name
SET_BEATS   : '\\set' [ \t\r\n]+ BEAM_OWNER? 'beatStructure' ;
// \set Timing.measurePosition = \musicLength 4*0: a bar starts here, which only checks that one
// does, like a |; WithoutEffect.java makes one of it
BAR_START   : '\\set' [ \t\r\n]+ ( ( 'Timing' | 'Score' ) [ \t\r\n]* '.' [ \t\r\n]* )?
              'measurePosition' [ \t\r\n]* '=' [ \t\r\n]* '\\musicLength' [ \t\r\n]+
              [0-9]+ '.'* '*0' ;
// \set Timing.measurePosition = \musicLength 4: a quarter of the bar is over, so a \partial 2. in
// a 4/4 bar; BarPlace.java reads the older #(ly:make-moment 1/4) too
BAR_PLACE   : '\\set' [ \t\r\n]+ ( 'Timing' | 'Score' ) [ \t\r\n]* '.' [ \t\r\n]*
              'measurePosition' [ \t\r\n]* '=' [ \t\r\n]* '\\musicLength' ;
BAR_MOMENT  : '\\set' [ \t\r\n]+ ( 'Timing' | 'Score' ) [ \t\r\n]* '.' [ \t\r\n]*
              'measurePosition' [ \t\r\n]* '=' ;
MOMENT      : '#(' [ \t\r\n]* 'ly:make-moment' [ \t\r\n]+ [0-9]+ [ \t\r\n/]+ [0-9]+
              [ \t\r\n]* ')' ;
// \set Timing.beatBase = #1/8: those beats are eighths, whatever the time signature counts
SET_BEAT_BASE : '\\set' [ \t\r\n]+ BEAM_OWNER? 'beatBase' ;
BEAT_BASE   : '#' [0-9]+ '/' [0-9]+ ;
// Older names of it, which LunaError.java refuses, except for a beat that the time signature has
// anyway; see WithoutEffect.java
SET_OLD_BEAT_BASE : '\\set' [ \t\r\n]+ BEAM_OWNER? ( 'baseMoment' | 'beatLength' )
              ( [ \t\r\n]* '=' [ \t\r\n]* '\\musicLength' [ \t\r\n]+
              [0-9]+ ( '*' [0-9]+ ( '/' [0-9]+ )? )? )? ;
// \set Timing.beamExceptions = #'(): also eighths in 4/4 go by the beat, not by half a bar
SET_ONLY_BY_BEAT : '\\set' [ \t\r\n]+ BEAM_OWNER? 'beamExceptions' ;
NO_EXCEPTIONS : '#\'()' ;
// \set subdivideBeams = ##t: a long group of short notes has fewer beams between its parts
SET_DIVIDED : '\\set' [ \t\r\n]+ BEAM_OWNER? 'subdivideBeams' ;
ON_OR_OFF   : '##' [tf] ;
// \set TabStaff.minimumFret = #5: the hand is that far up from here on
SET_LOWEST_FRET : '\\set' [ \t\r\n]+ 'TabStaff' [ \t\r\n]* '.' [ \t\r\n]* 'minimumFret' ;
// \set TabStaff.restrainOpenStrings = ##t: no open strings then either
SET_NO_OPEN : '\\set' [ \t\r\n]+ 'TabStaff' [ \t\r\n]* '.' [ \t\r\n]* 'restrainOpenStrings' ;
// \tabFullNotation: a \new TabStaff with stems, beams and rests too
FULL_TAB    : '\\tabFullNotation' ;
// Only a \with has these; TabOption.java refuses it in music, with the rest of its line
MISPLACED_TUNING : '\\set' [ \t\r\n]+ ( [a-zA-Z]+ [ \t]* '.' [ \t]* )? 'stringTunings' ~[\r\n]* ;
// Only right in front of the scores; LunaError.java refuses it in music, with the rest of its line
MISPLACED_SHAPE : '\\storePredefinedDiagram' ~[\r\n]* ;
// \predefinedFretboardsOff: a \new FretBoards has no common shapes from here on
SHAPES      : '\\predefinedFretboards' ( 'On' | 'Off' ) ;
FRET        : '#' [0-9]+ ;
fragment BEAM_OWNER : ( 'Timing' | 'Score' | 'Staff' | 'Voice' ) [ \t\r\n]* '.' [ \t\r\n]* ;
// \transposition bes: a written c' sounds like this note from here on, as on a clarinet in B flat
TRANSPOSITION : '\\transposition' ;
PIANO_STAFF : 'PianoStaff' ;
GRAND_STAFF : 'GrandStaff' ;  // The same, such as for a harp or an organ
STAFF_GROUP : 'StaffGroup' ;  // Several staves with a bracket in front, such as those of strings
CHOIR_STAFF : 'ChoirStaff' ;  // The same, but its barlines leave room for the words that are sung
CHORD_NAMES : 'ChordNames' ;
// \new FretBoards { <c e g c' e'>1 }: small grids of where the fingers go, only drawn
FRET_BOARDS : 'FretBoards' ;
CHORD_MODE  : '\\chordmode' [ \t\r\n]* '{' -> pushMode(CHORD_MODE_NOTES) ;
// \germanChords, in one of them: from here on B is H, and B flat is B; others have other names
CHORD_STYLE : '\\' ( 'english' | 'french' | 'german' | 'italian' | 'semiGerman' ) 'Chords' ;
CHORDS      : '\\chords' [ \t\r\n]* '{' -> pushMode(CHORD_MODE_NOTES) ;
FIGURED_BASS : 'FiguredBass' ;
FIGURE_MODE : '\\figuremode' [ \t\r\n]* '{' -> pushMode(FIGURE_MODE_BEATS) ;
FIGURES     : '\\figures' [ \t\r\n]* '{' -> pushMode(FIGURE_MODE_BEATS) ;
BREAK       : '\\break' ;  // \break, at the end of a bar: the next one starts a new line
PAGE_BREAK  : '\\pageBreak' ;  // the same, but it starts a new page too
// \noBreak at the end of a bar: the line goes on, and \noPageBreak: the page goes on
NO_BREAK    : '\\noBreak' ;
NO_PAGE_BREAK : '\\noPageBreak' ;
BREATHE     : '\\breathe' ;  // c4 \breathe d has a comma between the notes
CAESURA     : '\\caesura' ;  // c4 \caesura d has two strokes there, for a sudden pause
BAR         : '\\bar' ;  // \bar "||" is a barline of two lines
SECTION     : '\\section' ;  // The same as \bar "||", where a part of the piece ends
SECTION_LABEL : '\\sectionLabel' ;  // \sectionLabel "Trio": words over where a part starts
FINE        : '\\fine' ;  // Where the music ends, the last time it gets there
// \volta 2 \fine \volta 1 { e4 }: what is only played in these passes of a \repeat segno; and
// \volta 1,3 { d4 }: an ending for these passes
IN_PASSES   : '\\volta' ;
JUMP        : '\\jump' ;  // c1 \jump "D.S." has these words under the barline after the c
// \unfoldRepeats { \repeat volta 2 { c4 } } is c4 c4, without signs
UNFOLD_REPEATS : '\\unfoldRepeats' ;
CLEF        : '\\clef' ;
CLEF_NAME   : 'treble' | 'violin' | 'french' | 'soprano' | 'mezzosoprano' | 'alto' | 'tenor'
            | 'baritone' | 'varbaritone' | 'bass' | 'subbass' | 'percussion' | 'varpercussion'
            | 'tenorG' | 'tab' ;
OTTAVA      : '\\ottava' ;  // \ottava 1 writes the notes after it an octave lower, under an 8
// \stemUp, \slurDown, \tieNeutral: where the stems, slurs or ties are from here on; \dynamicUp has
// p, \< and so on over the staff, as in songs with their words under it, and \tupletUp the numbers
// and brackets of the tuplets that start after it over their notes; \dotsDown has the dots of notes
// on lines in the spaces under these; after a \once only the next note or rest goes by it
DIRECTION   : ( '\\once' [ \t\r\n]* )?
              '\\' ( 'stem' | 'slur' | 'tie' | 'phrasingSlur' | 'textSpanner' | 'dynamic'
              | 'tuplet' | 'dots' )
              ( 'Up' | 'Down' | 'Neutral' ) ;
// How far aside the notes of a voice stand when other voices have their stems on the same side:
// those with \shiftOff are nearest to where all notes are, and those with \shiftOnnn farthest away
SHIFT       : ( '\\once' [ \t\r\n]* )? '\\shift' ( 'Off' | 'On' | 'Onn' | 'Onnn' ) ;
// Two voices share one head where they have the same note: from \mergeDifferentlyHeadedOn on also
// when one of them has a half note, but not when the other has a quarter note, and from
// \mergeDifferentlyDottedOn on also when only one of them has a dot
HEAD_MERGE  : ( '\\once' [ \t\r\n]* )?
              '\\mergeDifferently' ( 'Headed' | 'Dotted' ) ( 'On' | 'Off' ) ;
// From \textLengthOn on what comes after the start of words such as c4^"pizz." waits for their end
TEXT_LENGTH : '\\textLength' ( 'On' | 'Off' ) ;
// How the slurs, ties or phrasing slurs that start from here on are drawn: \slurHalfDashed has the
// first half in dashes, and \slurHalfSolid the second one; after a \once only those that start at
// the next note
CURVE_STYLE : ( '\\once' [ \t\r\n]* )? '\\' ( 'slur' | 'tie' | 'phrasingSlur' )
              ( 'Solid' | 'Dashed' | 'Dotted' | 'HalfDashed' | 'HalfSolid' ) ;
// Whether each \< from here on is drawn as a wedge or written as cresc., and each \> as one of its
// words; a \cresc, \decresc or \dim is always written
HAIRPIN_STYLE : '\\' ( 'crescTextCresc' | 'crescHairpin' | 'dimTextDecresc' | 'dimTextDecr'
              | 'dimTextDim' | 'dimHairpin' )
              | '\\set' [ \t\r\n]+ SWITCH_OWNER? ( 'crescendoSpanner' | 'decrescendoSpanner' )
              [ \t\r\n]* '=' [ \t\r\n]* '#'? '\'' ( 'text' | 'hairpin' )
              | '\\unset' [ \t\r\n]+ SWITCH_OWNER? ( 'crescendo' | 'decrescendo' )
              ( 'Spanner' | 'Text' ) ;
// \set crescendoText = "molto": the word that each \< is written as, when it is not a wedge
HAIRPIN_TEXT : '\\set' [ \t\r\n]+ SWITCH_OWNER? ( 'crescendoText' | 'decrescendoText' ) ;
// \override TextSpanner.bound-details.left.text = \markup \bold "rit.": the words of each
// \startTextSpan after it; with words between quotes it is an OVERRIDE
LINE_TEXT   : ( '\\once' [ \t\r\n]* )? '\\override' [ \t\r\n]+
              ( ( 'Voice' | 'Staff' | 'Score' ) '.' )? 'TextSpanner.bound-details.left.text' ;
// \set Score.majorSevenSymbol = "maj7": what the names of chords have in place of a triangle
MAJOR_SEVENTH : '\\set' [ \t\r\n]+ ( [a-zA-Z]+ [ \t\r\n]* '.' [ \t\r\n]* )? 'majorSevenSymbol' ;
// From \autoBeamOff on only [ and ] make beams, as in songs, where each syllable has its own flag
AUTO_BEAM   : '\\autoBeam' ( 'Off' | 'On' ) ;
// How each \arpeggio from here on is drawn: with an arrow, or as a bracket or parenthesis instead
ARPEGGIO_SHAPE : '\\arpeggio' ( 'ArrowUp' | 'ArrowDown' | 'Bracket' | 'Parenthesis' | 'Normal' ) ;
// From \xNotesOn on the heads of notes are an x, as for words that are spoken, and from
// \harmonicsOn on they are diamonds; \deadNotesOn is the same as \xNotesOn, for muted strings;
// from \improvisationOn on they are slashes without accidentals, for a rhythm to improvise on;
// after \aikenHeads or \sacredHarpHeads they show the places of the notes in the scale of the key,
// up to an \unset shapeNoteStyles
HEAD_SHAPE  : '\\' ( 'xNotes' | 'deadNotes' | 'harmonics' | 'improvisation' ) ( 'On' | 'Off' )
            | '\\' ( 'aikenHeads' | 'sacredHarpHeads' ) 'Minor'?
            | '\\unset' [ \t\r\n]+ 'shapeNoteStyles' ;
// \xNote c4 is an x for a note, chord or { }, in <\xNote c e>4 for one note; so is \deadNote
CROSS       : '\\xNote' | '\\deadNote' ;
// \hide c4 has an empty place for its head, but keeps its stem and all else, and in <\hide c e>4
// only one note of a chord has that
HIDE_HEAD   : '\\hide' ;
// From \tiny on notes and rests and their signs are smaller, up to a \normalsize; after a \once
// only at the next note or rest
SIZE        : ( '\\once' [ \t\r\n]* )?
              '\\' ( 'teeny' | 'tiny' | 'small' | 'normalsize' | 'large' | 'huge' ) ;
// The same for the signs of a whole staff, and for the numbers of the bars of a score
STAFF_LOOK  : ( '\\' ( 'once' | 'undo' ) [ \t\r\n]* )? '\\' ( 'omit' | 'hide' ) [ \t\r\n]+
              ( 'Staff.' ( 'Clef' | 'KeySignature' | 'KeyCancellation' | 'TimeSignature'
              | 'BarLine' ) | 'Score.BarNumber' ) ;
// From \stopStaff to \startStaff a staff has no lines
STAFF_LINES : '\\' ( 'stopStaff' | 'startStaff' ) ;
// \set Staff.keepAliveInterfaces = #'(rest-interface note-head-interface): from here on rests keep
// the staff in a system too, up to an \unset
KEEP_ALIVE  : '\\set' [ \t\r\n]+ KEEP_ALIVE_NAME [ \t\r\n]* '=' [ \t\r\n]* '#\'(' [ \t\r\na-z-]* ')'
            | '\\unset' [ \t\r\n]+ KEEP_ALIVE_NAME ;
fragment KEEP_ALIVE_NAME : 'Staff' [ \t\r\n]* '.' [ \t\r\n]* 'keepAliveInterfaces' ;
// From \omit Stem on notes have no stems, up to an \undo \omit Stem, and from \hide Stem on they
// only have the room for them; TokenCheck.java refuses the names of other signs
OMIT        : ( '\\' ( 'once' | 'undo' ) [ \t\r\n]* )?
              ( '\\omit' [ \t\r\n]+ [a-zA-Z.]+ | '\\hide' [ \t\r\n]+ [A-Z] [a-zA-Z.]* ) ;
// \override NoteHead.color = "red" has the heads from there on in a color, up to a \revert
// NoteHead.color; SignColor.java refuses the names of other signs
COLOR       : ( '\\once' [ \t\r\n]* )? '\\override' [ \t\r\n]+ [a-zA-Z.]+ '.color'
              [ \t\r\n]* '=' [ \t\r\n]* '#'? '"' ~["\\\r\n]* '"'
            | '\\revert' [ \t\r\n]+ [a-zA-Z.]+ '.color' ;
// Any other one gets a clear error
OVERRIDE    : ( '\\once' [ \t\r\n]* )? '\\' ( 'override' | 'revert' )
              ( [ \t\r\n]+ [a-zA-Z.\-]+ ( [ \t\r\n]+ '#\'' [a-zA-Z\-]+ )?
                ( [ \t\r\n]* '=' [ \t\r\n]*
                  ( '#' ( ~[ \t\r\n"{}]* | [#']? '(' ~[(){}"]* ')' )
                  | '#'? '"' ~["\\\r\n]* '"' ) )? )? ;
// \shape #'((0 . 0) (0 . 1) (0 . 1) (0 . 0)) Slur moves the four points of the next slur;
// CommandAlias.java makes it a SIGN_LOOK, and refuses one without all of that
SHAPE       : '\\shape' ( [ \t\r\n]+ '#'? ['`] '(' ( [ \t\r\n]* '(' ~[(){}"]* ')' )* [ \t\r\n]* ')'
              [ \t\r\n]+ [a-zA-Z.]+ )? ;
// \tweak color "red" c4 has only the head of one note in a color, or all heads of a chord, and
// <\tweak color "red" c e>4 that of one of its notes
TWEAK_COLOR : '\\tweak' [ \t\r\n]+ 'color' [ \t\r\n]* '#'? '"' ~["\\\r\n]* '"' ;
// From \hideNotes on notes sound but are not drawn, as in an exercise that asks for them
HIDE        : '\\hideNotes' | '\\unHideNotes' ;
// After the >> of << { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>: only one voice again
ONE_VOICE   : '\\oneVoice' ;
KEY         : '\\key' ;
SCALE       : '\\' ( 'major' | 'minor' | 'ionian' | 'dorian' | 'phrygian' | 'lydian' | 'mixolydian'
            | 'aeolian' | 'locrian' ) ;
TIME        : '\\time' ;
// Free music without bars, from \cadenzaOn to \cadenzaOff
CADENZA     : '\\cadenza' ( 'On' | 'Off' ) ;
// Writes 4/4 and 2/2 as numbers from here on, and the other one with a C again
NUMERIC_TIMES : '\\numericTimeSignature' ;
DEFAULT_TIMES : '\\defaultTimeSignature' ;
// \accidentalStyle modern: when notes of this staff have accidentals from here on; without a name
// it gets a clear error
ACCIDENTAL_STYLE : '\\accidentalStyle' [ \t\r\n]+ ( [a-zA-Z.-]+ | '"' [a-zA-Z.-]+ '"' ) ;
TUPLET      : '\\tuplet' ;
// After \tupletSpan 4 each \tuplet starts anew every quarter, up to a \tupletSpan \default
TUPLET_SPAN : '\\tupletSpan' ;
// \scaleDurations 2/3 { c4 d }: each lasts two thirds of what is written, with no sign of a tuplet
SCALED      : '\\scaleDurations' ;
// \featherDurations 2/1 { c16[ d e f] }: each lasts twice as long as the one before, but all
// together last as long as written
FEATHERED   : '\\featherDurations' ;
TIMES       : '\\times' ;  // \times 2/3 { c8 d e } is \tuplet 3/2 { c8 d e }
// Small notes before the beat of the next one: \grace alone, \slashedGrace with a line through the
// flag, \appoggiatura with a slur, and \acciaccatura with both
GRACE       : '\\' ( 'grace' | 'slashedGrace' | 'acciaccatura' | 'appoggiatura' ) ;
// Small notes at the end of a note, such as after its trill: \afterGrace c2\trill { b,16 c } d2
AFTER_GRACE : '\\afterGrace' ;
// \after 8 \f c4: the dynamic or hairpin comes an eighth after the start of the note
AFTER       : '\\after' ;
FRACTION    : [0-9]+ '/' [0-9]+ ;  // 4/4 or 3/2, without spaces
PARTIAL     : '\\partial' ;  // \partial 4: a barline comes a quarter later
TEMPO       : '\\tempo' ;  // \tempo 4 = 90: from here on there are 90 quarters in a minute
MARK        : '\\mark' ;  // \mark \default: the next of A, B, C and so on, over the barline
DEFAULT     : '\\default' ;
// \segnoMark \default and \codaMark \default: signs over a barline, for a jump in the music
SEGNO       : '\\segnoMark' ;
CODA        : '\\codaMark' ;
// \textEndMark "D.S. al Coda": words that end at the barline
END_WORDS   : '\\textEndMark' ;
START_WORDS : '\\textMark' ;  // \textMark "Trio": words that start there
EQUALS      : '=' ;
// \new Staff = left, the same as \new Staff = "left"; ContextName.java refuses it after anything
// else than a \new, \context or \change, and a name that is also a note, such as c
BARE_NAME   : '=' [ \t\r\n]* PLAIN_NAME ;
fragment PLAIN_NAME : [a-zA-Z]+ ( [_-] [a-zA-Z]+ )* ;
// "Allegro", on one line; SymbolReader.java refuses what cannot be drawn, such as a backslash
STRING          : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' ;
// #"violin" and #'"violin" are the same as "violin"; CommandAlias.java makes it a STRING
HASH_STRING     : '#' '\''? '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' ;
UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* ;  // LunaError.java refuses it
NOTE_NAME   : NAME_OF_NOTE ;
// Each name in any language that NoteName.java has, which says if it is one in the language there
fragment NAME_OF_NOTE
    // d, fis (sharp), bes (flat), fisis and beses (double); es and as are short for ees and aes
    : [a-g] ( 'isis' | 'is' | 'eses' | 'es' )? | [ae] ( 'ses' | 's' )
    // Quarter tones: cih (half sharp), cisih (one and a half), ceh (half flat) and ceseh
    | [a-h] ( 'ih' | 'isih' | 'eh' | 'eseh' )
    // \language "english": cs or c-sharp, css, cx or c-sharpsharp, cf or c-flat, cff or c-flatflat
    | [a-g] ( 's' | 'ss' | 'x' | 'f' | 'ff'
            | '-' ( 'natural' | 'sharp' | 'sharpsharp' | 'flat' | 'flatflat' ) )
    // cqs (a quarter sharp), ctqs (three quarters), cqf (a quarter flat) and ctqf
    | [a-g] ( 'qs' | 'tqs' | 'qf' | 'tqf' )
    // \language "deutsch": h is B, and b is B flat; asas is A double flat
    | 'h' ( 'is' | 'isis' | 'eses' )? | 'asas'
    // e and a with a half flat can be eh and ah, and with one and a half eseh, asah and aseh
    | 'eh' | 'ah' | 'eseh' | 'asah' | 'aseh'
    // \language "italiano": do, dod (sharp), dodd, dob (flat) and dobb
    | ( 'do' | 're' | 'mi' | 'fa' | 'sol' | 'la' | 'si' ) ( 'd' | 'dd' | 'b' | 'bb' )?
    // dosd (a half sharp), dodsd (one and a half), dosb (a half flat) and dobsb
    | ( 'do' | 're' | 'mi' | 'fa' | 'sol' | 'la' | 'si' ) ( 'sd' | 'dsd' | 'sb' | 'bsb' )
    // \language "catalan": also dos and doss (sharps), and doqd or doqs, dotqd or dotqs, doqb and
    // dotqb, which are quarter tones
    | ( 'do' | 're' | 'mi' | 'fa' | 'sol' | 'la' | 'si' )
      ( 's' | 'ss' | 'qd' | 'qs' | 'tqd' | 'tqs' | 'qb' | 'tqb' ) ;
// The drums and cymbals of a drum set, each with a short name and a long one; DrumReader.java says
// what they are, and NoteReader.java refuses them outside of a \drummode
DRUM_NAME   : 'bda' | 'acousticbassdrum' | 'bd' | 'bassdrum' | 'ss' | 'sidestick'
            | 'sna' | 'acousticsnare' | 'sn' | 'snare' | 'sne' | 'electricsnare' | 'hc' | 'handclap'
            | 'tomfl' | 'lowfloortom' | 'tomfh' | 'highfloortom' | 'toml' | 'lowtom'
            | 'tomml' | 'lowmidtom' | 'tommh' | 'himidtom' | 'tomh' | 'hightom'
            | 'hhc' | 'closedhihat' | 'hh' | 'hihat' | 'hho' | 'openhihat'
            | 'hhho' | 'halfopenhihat'
            | 'hhp' | 'pedalhihat' | 'hhs' | 'splashhihat'
            | 'cymca' | 'crashcymbala' | 'cymc' | 'crashcymbal' | 'cymcb' | 'crashcymbalb'
            | 'cymra' | 'ridecymbala' | 'cymr' | 'ridecymbal' | 'cymrb' | 'ridecymbalb'
            | 'rb' | 'ridebell' | 'cymch' | 'chinesecymbal' | 'cyms' | 'splashcymbal'
            | 'cb' | 'cowbell' | 'vibs' | 'vibraslap'
            | 'ssh' | 'hisidestick' | 'ssl' | 'losidestick' | 'tamb' | 'tambourine'
            | 'bohm' | 'mutehibongo' | 'boh' | 'hibongo' | 'boho' | 'openhibongo'
            | 'bolm' | 'mutelobongo' | 'bol' | 'lobongo' | 'bolo' | 'openlobongo'
            | 'cghm' | 'mutehiconga' | 'cglm' | 'muteloconga' | 'cgho' | 'openhiconga'
            | 'cgh' | 'hiconga' | 'cglo' | 'openloconga' | 'cgl' | 'loconga'
            | 'timh' | 'hitimbale' | 'timl' | 'lotimbale' | 'agh' | 'hiagogo' | 'agl' | 'loagogo'
            | 'cab' | 'cabasa' | 'mar' | 'maracas' | 'whs' | 'shortwhistle'
            | 'whl' | 'longwhistle' | 'guis' | 'shortguiro' | 'guil' | 'longguiro'
            | 'gui' | 'guiro' | 'cl' | 'claves' | 'wbh' | 'hiwoodblock' | 'wbl' | 'lowoodblock'
            | 'cuim' | 'mutecuica' | 'cuio' | 'opencuica' | 'trim' | 'mutetriangle'
            | 'tri' | 'triangle' | 'trio' | 'opentriangle' ;
REST        : 'r' ;
PLACED_REST : '\\rest' ;  // a'4\rest is a rest at the height of that note
SAME_CHORD  : 'q' ;  // <c e g>4 q8 has the same chord twice
SKIP_LENGTH : '\\skip' ;  // \skip 4 is s4, but it is no length to repeat; that of \skip c4 is
SKIP_REST   : 's' ;  // s4 lasts as long as r4, but no rest is drawn
BAR_REST    : 'R' ;  // R1 is a rest for a whole bar of 4/4, and R2. for one of 3/4
// \compressMMRests { R1*4 } has one bar for all four, with a 4 over it, wherever all staves rest;
// from \compressEmptyMeasures on every R does
COMPRESS    : '\\compressMMRests' ;
EMPTY_BARS  : '\\compressEmptyMeasures' | '\\expandEmptyMeasures' ;
MULTIPLY    : '*' ;  // R1*4 rests for four such bars, and c4*2/3 is a shorter quarter
SHOWN       : '!' ;  // c!4 has its accidental in any case, here a natural
SHOWN_IN_PARENTHESES : '?' ;  // The same in parentheses
OCTAVE_UP   : '\'' ;
OCTAVE_DOWN : ',' ;
DOT         : '.' ;  // d4. is a dotted quarter
TIE         : '~' ;  // d2~ d4 holds the d on
// c4\bendAfter -4 falls to nothing after the note, by four steps of the staff, and 4 rises
BEND        : '\\bendAfter' [ \t\r\n]* '#'? [-+]? [0-9]+ ;
OPEN_TIE_AFTER  : '\\laissezVibrer' ;  // A tie to nothing: let the note ring on
OPEN_TIE_BEFORE : '\\repeatTie' ;  // A tie from nothing, such as at the start of a second ending
GLISSANDO   : '\\glissando' ;  // c4\glissando g slides from c to g
HARMONIC    : '\\harmonic' ;  // <c f\harmonic>4: the string is only touched at the f, a diamond
ARPEGGIO    : '\\arpeggio' ;  // <c e g>4\arpeggio is played from the lowest note up
SLUR_START  : '(' ;  // c4( d e) joins the three notes with a slur
SLUR_END    : ')' ;
PHRASE_START : '\\(' ;  // c4\( d( e) f\) joins them all with a longer slur, around the others
PHRASE_END  : '\\)' ;
// c4\=1( d\=2( e\=1) f\=2): with labels, slurs of one voice can overlap; one without a number, or
// with a name, gets a clear error
SLUR_LABEL  : '\\=' ( [ \t\r\n]* ( [0-9]+ | '"' ~["\r\n]* '"' | [a-zA-Z]+ ) )? ;
TRILL_START : '\\startTrillSpan' ;  // c4\startTrillSpan d e\stopTrillSpan: a trill up to the e
TRILL_END   : '\\stopTrillSpan' ;
// c4\tweak bound-details.left.text "rit." \startTextSpan d e\stopTextSpan: rit. - - - over them
LINE_WORDS  : '\\tweak' [ \t\r\n]+ 'bound-details.left.text' ;
// c4-\tweak X-offset #-2 \mf: the dynamic starts two spaces to the left of its note
DYNAMIC_START : '\\tweak' [ \t\r\n]+ ( 'DynamicText.' )? 'X-offset' [ \t\r\n]*
              '#'? [+\-]? ( [0-9]+ ( '.' [0-9]* )? | '.' [0-9]+ ) ;
// c4-\tweak padding #2 ^"a": how one sign looks; SignTweak.java gives it to the sign after it
SIGN_TWEAK  : '\\tweak' [ \t\r\n]+ ( [a-zA-Z]+ '.' )?
              ( 'extra-offset' | 'padding' | 'font-size' | 'self-alignment-X' ) [ \t\r\n]*
              ( '#'? [+\-]? ( [0-9]+ ( '.' [0-9]* )? | '.' [0-9]+ ) | '#' [a-zA-Z]+
              | '#\'(' ~[(){}"%]* ')' ) ;
// \tweak Beam.positions #'(1 . 0.5) c8 d e f: the same in front of the first note of a beam, and
// \tweak TupletNumber.Y-offset #3.75 \tuplet 3/2 { c8 d e } in front of a tuplet
BEFORE_TWEAK : '\\tweak' [ \t\r\n]+ ( ( 'Beam.' )? 'positions' | ( 'TupletNumber.' )? 'Y-offset' )
              [ \t\r\n]* ( '#'? [+\-]? ( [0-9]+ ( '.' [0-9]* )? | '.' [0-9]+ )
              | '#\'(' ~[(){}"%]* ')' ) -> type(SIGN_TWEAK) ;
TWEAK       : '\\tweak' ( [ \t\r\n]+ [a-zA-Z.\-]+ )? ;  // any other one gets a clear error
LINE_START  : '\\startTextSpan' ;
LINE_END    : '\\stopTextSpan' ;
BEAM_START  : '[' ;  // c8[ d r] has one beam, whatever the time signature is
BEAM_END    : ']' ;
TREMOLO     : ':' ;  // c4:16 is struck again and again, as four sixteenths
// The three pedals of a piano: in c4\sustainOn d e\sustainOff c and d ring on until e;
// in c4\sostenutoOn d e\sostenutoOff only c does; in c4\unaCorda d e\treCorde c and d are softer
PEDAL_DOWN  : '\\' ( 'sustainOn' | 'sostenutoOn' | 'unaCorda' ) ;
PEDAL_UP    : '\\' ( 'sustainOff' | 'sostenutoOff' | 'treCorde' ) ;
// c4\< d e\! gets louder from c to e, and \> softer; c4\cr d e\endcr says the same
CRESCENDO   : LOUDER ;
DECRESCENDO : SOFTER ;
HAIRPIN_END : END_OF_HAIRPIN ;
fragment LOUDER : '\\<' | '\\cr' ;
fragment SOFTER : '\\>' | '\\decr' ;
fragment END_OF_HAIRPIN : '\\!' | '\\end' ( 'cr' | 'decr' | 'cresc' | 'decresc' | 'dim' ) ;
// c4\cresc d e\! is the same as c4\< d e\!, but with cresc. written under it
HAIRPIN_WORD : '\\' ( 'cresc' | 'decresc' | 'dim' ) ;
// c4\melisma d e\melismaEnd f: one syllable is sung to the first three notes
MELISMA_START : '\\melisma' ;
MELISMA_END   : '\\melismaEnd' ;
NO_BEAM     : '\\noBeam' ;  // c8\noBeam keeps its flag
// c4\p is soft from there on, and in c4\sfz only the c is suddenly loud
DYNAMIC     : LOUDNESS ;
fragment LOUDNESS :
              '\\' ( 'ppppp' | 'pppp' | 'ppp' | 'pp' | 'p' | 'mp' | 'mf' | 'f' | 'ff' | 'fff'
            | 'ffff' | 'fffff' | 'sf' | 'sff' | 'sfz' | 'fz' | 'rfz' | 'fp' | 'sfp' | 'sp'
            | 'spp' | 'n' ) ;  // \n is niente: barely to be heard
// c4#(make-dynamic-script (markup #:normal-text #:italic "dolce")) has words in place of a dynamic;
// Loudness.java reads them
DYNAMIC_WORDS : LOUDNESS_WORDS -> type(DYNAMIC) ;
fragment LOUDNESS_WORDS : '#(' [ \t\r\n]* 'make-dynamic-script' PROGRAM* ')' ;
fragment PROGRAM : '(' PROGRAM* ')' | '"' ( ~["\\] | '\\' . )* '"' | ~[()"] ;
BREVE       : '\\breve' ;  // c\breve lasts as long as two whole notes
LONGA       : '\\longa' ;  // and c\longa as long as four
NUMBER      : [0-9]+ ;  // a duration (1 2 4 to 256), a repeat count, or beats a minute
BAR_CHECK   : '|' ;
BAR_NUMBER_CHECK : '\\barNumberCheck' ;  // \barNumberCheck 20: this is in bar 20
CHORD_START : '<' ;  // <c e g>4 is three notes at the same time
CHORD_END   : '>' ;
// c4-. is short, c4-> is struck harder: each has a short name and a long one; c4^. has it over the
// note and c4_. under it
STACCATO      : [-^_] '.' | '\\staccato' ;
STACCATISSIMO : [-^_] '!' | '\\staccatissimo' ;
TENUTO        : [-^_] '-' | '\\tenuto' ;
PORTATO       : [-^_] '_' | '\\portato' ;
ACCENT        : [-^_] '>' | '\\accent' ;
MARCATO       : [-^_] '^' | '\\marcato' ;
// c4\fermata is held for as long as the musicians like, c4\shortfermata less, the others longer
FERMATA       : '\\' ( 'fermata' | 'veryshortfermata' | 'shortfermata' | 'longfermata'
              | 'verylongfermata' | 'henzeshortfermata' | 'henzelongfermata' ) ;
// c4\downbow: string players start this note at the hand's end of the bow, and \upbow at the tip
DOWN_BOW      : '\\downbow' ;
UP_BOW        : '\\upbow' ;
// Ornaments, and what a string player does: a harmonic (\flageolet), an open string, a pluck by the
// left hand (\stopped) or one that snaps; \espressivo swells and fades; \lheel and \rtoe are the
// left heel and the right toe of an organist; \segno and \coda stand at a note here;
// \bachschleifer slides up to its note, and \signumcongruentiae is where the next voice of a canon
// comes in
TECHNIQUE     : '\\' ( 'trill' | 'prall' | 'prallprall' | 'prallmordent' | 'upprall' | 'downprall'
              | 'prallup' | 'pralldown' | 'lineprall' | 'mordent' | 'upmordent' | 'downmordent'
              | 'turn' | 'reverseturn' | 'slashturn' | 'haydnturn'
              | 'flageolet' | 'open' | 'halfopen' | 'stopped' | 'snappizzicato'
              | 'espressivo' | 'heel' | 'toe' | 'lheel' | 'ltoe' | 'rheel' | 'rtoe'
              | 'varheel' | 'vartoe' | 'heelcircle' | 'bachschleifer' | 'signumcongruentiae'
              | 'segno' | 'coda' | 'varcoda' ) ;
// c4^"pizz." has words over it, and c4_"dolce" or c4-"dolce" under it; so does c4^\fermata, but
// c4-\fermata is the same as c4\fermata; LunaError.java refuses them in front of anything else
OVER          : '^' ;
UNDER         : '_' | '-' ;
FINGER        : [-^_] [0-9]+ ;  // c4-1 is played with the first finger, and c4-0 with none
THUMB         : [-^_]? '\\thumb' ;  // The thumb of a cellist, which lies across the strings
// c4\5 is played on the fifth string of a guitar or the like: a number in a circle
STRING_NUMBER : [-^_]? '\\' [0-9]+ ;
// c4\rightHandFinger 1 is plucked with the thumb: p, and i, m, a and x for the other fingers
PLUCK         : [-^_]? '\\rightHandFinger' [ \t\r\n]* '#'? [0-9]+ ;
// c4^\markup \italic "dolce" has a style, and in c4^\markup { più \dynamic f } each part has its
// own; the commands go up to the first words, sign or brace
MARKUP      : '\\markup' -> pushMode(MARKUP_HEAD_MODE) ;
PITCHED_TRILL : '\\pitchedTrill' ;  // \pitchedTrill c4\startTrillSpan es d\stopTrillSpan
// \parenthesize c4, for a note that may be left out or is hardly heard
PARENTHESIZE  : '\\parenthesize' ;
// \melody or \slow_part: the notes of music melody { ... } or slow_part = { ... }, defined before
// it; LunaError.java refuses a name without such music
MUSIC_NAME    : '\\' PLAIN_NAME ;
// \tag #'part is \tag "part", and \scaleDurations #'(2 . 3) is \scaleDurations 2/3;
// HashValue.java makes them the short ones, and refuses any other # with a clear error
HASH_BELOW_ZERO : '#-' [0-9]+ ;  // The #-1 of \ottava #-1; the #1 of \ottava #1 is a FRET
HASH_CODE     : '#' '\''? ( '(' ( ~[(){}"]* ')' )? | [a-zA-Z#:] [a-zA-Z0-9_:#-]* ) ;
// Any other word: cd is not c and then d, and \relativec is not \relative c;
// LunaError.java refuses it
WORD        : '\\'? [a-zA-Z]+ ;
MUSIC_WS    : [ \t\r\n]+ -> skip ;
// The same comments as outside of the music
MUSIC_LINE_COMMENT     : LINE -> skip ;
MUSIC_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
MUSIC_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside the { ... } of a \header or \with: names, each with words, such as title = "Little Waltz",
// and in a \with what the staff looks like
mode FIELDS_MODE;

// Not in quotes, so that errors say '}' and '=' for those of the music
FIELDS_END      : [}] -> type(RBRACE), popMode ;
FIELD_EQUALS    : [=] -> type(EQUALS) ;
FIELD_STRING    : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
FIELD_HASH_STRING : HASH_STRING -> type(HASH_STRING) ;
FIELD_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
// instrumentName = \markup \column { "Clarinet" "in B" }
FIELD_MARKUP    : MARKUP -> type(MARKUP), pushMode(MARKUP_HEAD_MODE) ;
// \override StaffSymbol.line-count = #2, or drumStyleTable = #timbales-style
FIELD_OVERRIDE  : '\\override' ;
// \omit TimeSignature, only in a \with; StaffLook.java refuses the names of other signs
// \remove Time_signature_engraver is the same as \omit TimeSignature
FIELD_LOOK      : '\\' ( 'omit' | 'hide' ) [ \t\r\n]+ [a-zA-Z.]+
                | '\\remove' ( [ \t\r\n]+ 'Time_signature_engraver'
                             | [ \t\r\n]* '"Time_signature_engraver"' ) ;
// \consists Span_arpeggio_engraver or \remove System_start_delimiter_engraver; ArpeggioReader.java
// and GroupSign.java refuse all others
FIELD_CONSISTS  : '\\' ( 'consists' | 'remove' ) ( [ \t\r\n]+ [a-zA-Z_]+ | [ \t\r\n]* '"' [a-zA-Z_]+ '"' )? ;
// stringTunings = \stringTuning <c g d' a'>; Tuning.java reads its notes
OWN_TUNING      : STRING_TUNING ;
fragment STRING_TUNING : '\\stringTuning' ( [ \t\r\n]* '<' ~[<>{}"%\\]* '>' )? ;
// Also the #(magstep -4) for the lines of a smaller staff
FIELD_CODE      : '#\'(' ~[(){}"=%]* ')' | '#(' [ \t\r\n]* 'magstep' ~[(){}"=%]* ')'
                | '#' ~[ \t\r\n{}="%]* | '-'? [0-9]+ ;
// Anything else, also with braces of its own, so that Java can say what is wrong with it
FIELD           : ~[ \t\r\n{}="%]+ ;
FIELD_LBRACE    : [{] -> type(FIELD), pushMode(FIELDS_MODE) ;
FIELDS_WS       : [ \t\r\n]+ -> skip ;
FIELDS_LINE_COMMENT     : LINE -> skip ;
FIELDS_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
FIELDS_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside \addlyrics { ... } or \lyricsto "alto" { ... }: Twin -- kle has a hyphen between its
// syllables, Ah __ a line under the notes that it is held for, _ skips a note, and a_b or "a b" is
// one syllable with a space; \markup \italic la is one in a style of its own
mode LYRICS_MODE;

LYRICS_END      : [}] -> type(RBRACE), popMode ;
HYPHEN          : '--' ;
EXTENDER        : '__' ;
LYRICS_SKIP     : '_' ;
LYRICS_STRING   : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
LYRICS_HASH_STRING : HASH_STRING -> type(HASH_STRING) ;
LYRICS_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
// \set stanza = "1.": the number of a verse, in front of the syllable after it
VERSE_NUMBER    : '\\set' [ \t\r\n]+ 'stanza' [ \t\r\n]* '=' ;
// \once \override LyricText.self-alignment-X = #LEFT: this syllable starts where its note does;
// \override LyricText.font-size = #2: those from here on are larger; the same for bold ones and so
// on
SYLLABLE_PLACE  : ( '\\once' [ \t\r\n]* )? '\\' ( 'override' | 'revert' ) [ \t\r\n]+
                  ( 'Lyrics' [ \t\r\n]* '.' [ \t\r\n]* )? 'LyricText'
                  ( [ \t\r\n]* '.' [ \t\r\n]* | [ \t\r\n]+ '#\'' )
                  ( 'self-alignment-X' | 'font-size' | 'font-series' | 'font-shape' )
                  ( [ \t\r\n]* '=' [ \t\r\n]* '#' ~[ \t\r\n{}"%\\]+ )? ;
LYRICS_MARKUP   : MARKUP -> type(MARKUP), pushMode(MARKUP_HEAD_MODE) ;
// la4 | lo4: a bar must start here; la| is a syllable
LYRICS_BAR_CHECK : '|' ;
// \time 3/4 or \partial 4, which the music has too; LyricsTime.java refuses others
LYRICS_TIME     : '\\time' [ \t\r\n]* [0-9]+ [ \t\r\n]* '/' [ \t\r\n]* [0-9]+ ;
LYRICS_PARTIAL  : '\\partial' [ \t\r\n]* SYLLABLE_LENGTH ;
SYLLABLE        : ~[ \t\r\n{}"%\\0-9|] ~[ \t\r\n{}"%\\0-9]* ;
// \skip 1 is the same as _, and in a \lyricmode it lasts that long
SYLLABLE_SKIP   : '\\skip' ;
// The 4. of la4., or the 4*2/3 of la4*2/3, only in a \lyricmode or after a \skip
SYLLABLE_LENGTH : ( [0-9]+ | '\\breve' | '\\longa' ) '.'*
                  ( [ \t\r\n]* '*' [ \t\r\n]* [0-9]+ ( '/' [0-9]+ )? )? ;
// \repeat unfold 2 { la lo } is la lo la lo
LYRICS_REPEAT   : '\\repeat' [ \t\r\n]+ ( 'unfold' | '"unfold"' ) [ \t\r\n]+ [0-9]+ ;
// \tag "part" la, or \keepWithTag #'part { la } around such ones, with one name or more of them
LYRICS_TAG      : '\\' ( 'tag' | 'keepWithTag' | 'removeWithTag' ) [ \t\r\n]* LYRICS_TAG_NAMES ;
fragment LYRICS_TAG_NAMES
                : '#'? LYRICS_TAG_NAME ( [ \t\r\n]* ',' [ \t\r\n]* '#'? LYRICS_TAG_NAME )*
                | '#\'' ANY_NAME
                | '#\'(' [ \t\r\n]* ANY_NAME ( [ \t\r\n]+ ANY_NAME )* [ \t\r\n]* ')' ;
fragment LYRICS_TAG_NAME : '"' ~["\\\r\n]* '"' ;
// { la } and \lyricmode { la } are the same among syllables
LYRICS_LBRACE   : ( '\\lyricmode' [ \t\r\n]* )? '{' -> pushMode(LYRICS_MODE) ;
// \words, which VariableTable.java makes a MUSIC_NAME; LunaError.java refuses any other command
LYRICS_OTHER    : '\\' PLAIN_NAME? ;
LYRICS_WS       : [ \t\r\n]+ -> skip ;
LYRICS_LINE_COMMENT     : LINE -> skip ;
LYRICS_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
LYRICS_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Right after \markup: commands, and then the only words, sign or brace that they are for
mode MARKUP_HEAD_MODE;

HEAD_LBRACE     : [{] -> type(MARKUP_LBRACE), mode(MARKUP_MODE) ;
HEAD_SIGN       : MARKUP_SIGN -> type(MARKUP_SIGN), popMode ;
HEAD_GLYPH      : MARKUP_GLYPH -> type(MARKUP_GLYPH), popMode ;
HEAD_DIAGRAM    : MARKUP_DIAGRAM -> type(MARKUP_DIAGRAM), popMode ;
HEAD_SPACE      : MARKUP_SPACE -> type(MARKUP_SPACE), popMode ;
HEAD_NOTE       : MARKUP_NOTE -> type(MARKUP_NOTE), popMode ;
HEAD_COMMAND    : MARKUP_COMMAND -> type(MARKUP_COMMAND) ;
HEAD_NUMBER     : MARKUP_NUMBER -> type(MARKUP_NUMBER) ;
HEAD_STRING     : MARKUP_STRING -> type(STRING), popMode ;
HEAD_HASH_STRING : HASH_STRING -> type(HASH_STRING), popMode ;
HEAD_UNCLOSED_STRING : MARKUP_UNCLOSED_STRING -> type(UNCLOSED_STRING), popMode ;
HEAD_WORD       : MARKUP_WORD -> type(MARKUP_WORD), popMode ;
HEAD_WS         : [ \t\r\n]+ -> skip ;
HEAD_LINE_COMMENT     : LINE -> skip ;
HEAD_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
HEAD_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;
// Nothing that it could be for; LunaError.java refuses it
NO_MARKUP       : [}] -> popMode ;

// Inside \markup { ... }: words, with or without quotes, commands such as \bold for what is right
// after them, signs, and braces around several of these
mode MARKUP_MODE;

MARKUP_END      : [}] -> type(RBRACE), popMode ;
MARKUP_LBRACE   : [{] -> pushMode(MARKUP_MODE) ;
MARKUP_SIGN     : '\\' ( 'flat' | 'natural' | 'sharp' | 'doubleflat' | 'doublesharp' | 'semiflat'
                | 'sesquiflat' | 'semisharp' | 'sesquisharp' ) ;
// \musicglyph "scripts.segno"
MARKUP_GLYPH    : '\\musicglyph' [ \t\r\n]* '#'? '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' ;
// \fret-diagram "6-x;5-3;4-2;3-o;2-1;1-o;"; DiagramReader.java reads what is in it
MARKUP_DIAGRAM  : '\\fret-diagram' '-terse'? [ \t\r\n]* '#'? '"' ~["\\\r\n]* '"' ;
// \note { 4. } #1 is a dotted quarter with its stem up; MarkupReader.java reads what is in it
MARKUP_NOTE     : '\\note' [ \t\r\n]* '{' ~["{}%]* '}' ( [ \t\r\n]* '#' ~[ \t\r\n{}"%\\]* )? ;
// \hspace #3 is only some room, and \raise #1, \lower #1, \halign #-1 and \translate #'(1 . 2) move
// what is after them; MarkupMove.java reads the numbers
MARKUP_SPACE    : '\\hspace' [ \t\r\n]* MARKUP_NUMBER ;
MARKUP_COMMAND  : '\\' [a-zA-Z\-]*
                | '\\' ( 'raise' | 'lower' | 'halign' ) [ \t\r\n]* MARKUP_NUMBER
                | '\\translate' [ \t\r\n]* '#' '\''? '(' ~[(){}"%\\]* ')'
                | '\\with-color' [ \t\r\n]* '#'? '"' ~["\\\r\n]* '"' ;
MARKUP_STRING   : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
MARKUP_HASH_STRING : HASH_STRING -> type(HASH_STRING) ;
MARKUP_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
// The number after a \fontsize; MarkupReader.java refuses any other
MARKUP_NUMBER   : '#' ~[ \t\r\n{}"%\\]* ;
MARKUP_WORD     : ~[ \t\r\n{}"%\\]+ ;
MARKUP_WS       : [ \t\r\n]+ -> skip ;
MARKUP_LINE_COMMENT     : LINE -> skip ;
MARKUP_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
MARKUP_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside \chordmode { ... }: c1 is a C major chord, g4:7 a seventh chord on G, a:m/c an A minor
// one with C in the bass, and fis:m7.5- a half-diminished one; r is no chord, and s nothing at all
mode CHORD_MODE_NOTES;

CHORDS_END      : [}] -> type(RBRACE), popMode ;
CHORD_ROOT      : NAME_OF_NOTE -> type(NOTE_NAME) ;
CHORD_REST      : 'r' -> type(REST) ;
CHORD_SKIP      : 's' -> type(SKIP_REST) ;
CHORD_NUMBER    : [0-9]+ -> type(NUMBER) ;
CHORD_BREVE     : '\\breve' -> type(BREVE) ;
CHORD_LONGA     : '\\longa' -> type(LONGA) ;
CHORD_DOT       : '.' -> type(DOT) ;
CHORD_UP        : '\'' -> type(OCTAVE_UP) ;
CHORD_DOWN      : ',' -> type(OCTAVE_DOWN) ;
CHORD_NAME_STYLE : CHORD_STYLE -> type(CHORD_STYLE) ;
CHORD_SHAPES    : SHAPES -> type(SHAPES) ;
CHORD_BAR_CHECK : '|' -> type(BAR_CHECK) ;
// :m7.5- after the root and its length, which ChordSteps.java reads
CHORD_KIND      : ':' [a-z0-9.+\-]* ;
// ^7.9 takes these steps out of the chord
CHORD_REMOVED   : '^' [a-z0-9.+\-]* ;
// /e has E in the bass, and /+e adds it under the chord
CHORD_BASS      : '/' '+'? NAME_OF_NOTE ;
// c1:7\p and c1\< g\!: how loud a chord in a staff is
CHORD_LOUDNESS  : LOUDNESS -> type(DYNAMIC) ;
CHORD_LOUDER    : LOUDER -> type(CRESCENDO) ;
CHORD_SOFTER    : SOFTER -> type(DECRESCENDO) ;
CHORD_HAIRPIN_END : END_OF_HAIRPIN -> type(HAIRPIN_END) ;
// Anything else; LunaError.java refuses it
CHORD_OTHER     : '\\' [a-zA-Z]* | ~[ \t\r\n}%] ;
CHORD_WS        : [ \t\r\n]+ -> skip ;
CHORD_LINE_COMMENT     : LINE -> skip ;
CHORD_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
CHORD_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside \figuremode { ... }: <6 4>4 is a 6 over a 4 that last a quarter; r and s are no figures
mode FIGURE_MODE_BEATS;

FIGURE_MODE_END : [}] -> type(RBRACE), popMode ;
FIGURES_OPEN    : [<] -> pushMode(FIGURE_MODE_STACK) ;
FIGURE_REST     : 'r' -> type(REST) ;
FIGURE_SKIP     : 's' -> type(SKIP_REST) ;
FIGURE_LENGTH   : [0-9]+ -> type(NUMBER) ;
FIGURE_FRACTION : [0-9]+ '/' [0-9]+ -> type(FRACTION) ;
FIGURE_BREVE    : '\\breve' -> type(BREVE) ;
FIGURE_LONGA    : '\\longa' -> type(LONGA) ;
FIGURE_DOT      : '.' -> type(DOT) ;
FIGURE_MULTIPLY : '*' -> type(MULTIPLY) ;
FIGURE_BAR_CHECK : '|' -> type(BAR_CHECK) ;
// From here on a figure that stays the same is a line, or a number again
FIGURE_LINES    : '\\bassFigureExtenders' ( 'On' | 'Off' ) ;
// \repeat unfold 2 { <6>2 } \alternative { { <7>2 } { <5>2 } }, read as in music
// Each starts with a [ ], as a word that is written twice as '...' has no name in error messages
FIGURE_REPEAT   : [\\] 'repeat' -> type(REPEAT) ;
FIGURE_UNFOLD   : ( [u] 'nfold' | '"unfold"' ) -> type(UNFOLD) ;
FIGURE_VOLTA    : ( [v] 'olta' | '"volta"' ) -> type(VOLTA) ;
FIGURE_SEGNO    : ( [s] 'egno' | '"segno"' ) -> type(SEGNO_REPEAT) ;
FIGURE_PERCENT  : ( [p] 'ercent' | '"percent"' ) -> type(PERCENT) ;
FIGURE_TREMOLO  : ( [t] 'remolo' | '"tremolo"' ) -> type(TREMOLO_REPEAT) ;
FIGURE_ENDINGS  : [\\] 'alternative' -> type(ALTERNATIVE) ;
FIGURE_PASSES   : [\\] 'volta' -> type(IN_PASSES) ;
FIGURE_COMMA    : [,] -> type(OCTAVE_DOWN) ;
FIGURE_LBRACE   : [{] -> type(MUSIC_LBRACE), pushMode(FIGURE_MODE_BEATS) ;
// Anything else; FigureError.java refuses it
FIGURE_OTHER    : '\\' [a-zA-Z]* | ~[ \t\r\n}%] ;
FIGURE_WS       : [ \t\r\n]+ -> skip ;
FIGURE_LINE_COMMENT     : LINE -> skip ;
FIGURE_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
FIGURE_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside < ... >: the figures of one beat, from the top down; signs that other modes have too are
// written as sets here, so that errors go on to name them as '>'
mode FIGURE_MODE_STACK;

FIGURES_CLOSE    : [>] -> popMode ;
FIGURE_NUMBER    : [0-9]+ -> type(NUMBER) ;
FIGURE_EMPTY     : [_] ;  // A row without a figure, or with only an accidental, as in _+
FIGURE_STRING    : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
FIGURE_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
// 6+ has a sharp, 6- a flat, 6! a natural, and 6[+] a sharp in brackets
FIGURE_ALTERATION : [+\-!]+ | '[' [ \t]* [+\-!]+ [ \t]* ']' ;
FIGURE_SLASH     : [/] ;
FIGURE_BACKSLASH : '\\' [\\] ;
FIGURE_PLUS      : '\\' [+] ;
FIGURE_AGAIN     : '\\' [!] ;  // Written out, also where it could be a line
FIGURE_LBRACKET  : [[] ;
FIGURE_RBRACKET  : [\]] ;
STACK_OTHER      : ( '\\' [a-zA-Z]* | ~[ \t\r\n%] ) -> type(FIGURE_OTHER) ;
STACK_WS         : [ \t\r\n]+ -> skip ;
STACK_LINE_COMMENT     : LINE -> skip ;
STACK_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
STACK_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// After \storePredefinedDiagram #default-fret-table: a chord, and then its strings and its shape
mode STORED_SHAPE_MODE;

STORED_SHAPE     : ( '#' [a-z0-9\-]+ | STRING_TUNING ) [ \t\r\n]*
                   '#'? '"' ~["\\\r\n]* '"' -> popMode ;
STORED_CHORD_MODE : '\\chordmode' [ \t\r\n]* '{' -> type(CHORD_MODE), pushMode(CHORD_MODE_NOTES) ;
STORED_CHORD_START : [<] -> type(CHORD_START) ;
STORED_CHORD_END : [>] -> type(CHORD_END) ;
STORED_NOTE      : NAME_OF_NOTE -> type(NOTE_NAME) ;
STORED_UP        : ['] -> type(OCTAVE_UP) ;
STORED_DOWN      : [,] -> type(OCTAVE_DOWN) ;
STORED_OTHER     : ~[ \t\r\n%] ;  // LunaError.java refuses it
STORED_WS        : [ \t\r\n]+ -> skip ;
STORED_LINE_COMMENT     : LINE -> skip ;
STORED_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
STORED_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// After melody =: up to its first { or <<, or the name of another one. Each word starts with a [ ],
// so that errors go on to name it by its first place in this file
mode VALUE_MODE;

VALUE_LBRACE    : [{] -> type(MUSIC_LBRACE), mode(MUSIC_MODE) ;
VALUE_SIM_START : [<] '<' -> type(SIM_START), mode(MUSIC_MODE) ;
VALUE_SEQUENTIAL   : IN_A_ROW -> type(MUSIC_LBRACE), mode(MUSIC_MODE) ;
VALUE_SIMULTANEOUS : AT_ONE_TIME -> type(SIMULTANEOUS), mode(MUSIC_MODE) ;
VALUE_LYRICS    : [\\] 'lyricmode' [ \t\r\n]* '{' -> type(LYRIC_MODE), mode(LYRICS_MODE) ;
VALUE_LYRICS_START : [\\] 'lyrics' [ \t\r\n]* '{' -> type(LYRICS_START), mode(LYRICS_MODE) ;
VALUE_LYRICS_TO : [\\] 'lyricsto' [ \t\r\n]* ( '"' ~["\\\r\n]* '"' | PLAIN_NAME )
                  [ \t\r\n]* '{' -> type(LYRICS_TO), mode(LYRICS_MODE) ;
VALUE_LYRICS_TO_NAMED : [\\] 'lyricsto' [ \t\r\n]* ( '"' ~["\\\r\n]* '"' | PLAIN_NAME )
                  -> type(LYRICS_TO_NAMED) ;
VALUE_FIGURES   : [\\] 'figuremode' [ \t\r\n]* '{' -> type(FIGURE_MODE), mode(FIGURE_MODE_BEATS) ;
VALUE_FIGURED   : [\\] 'figures' [ \t\r\n]* '{' -> type(FIGURES), mode(FIGURE_MODE_BEATS) ;
VALUE_NAMED_CHORDS : [\\] 'chords' [ \t\r\n]* '{' -> type(CHORDS), mode(CHORD_MODE_NOTES) ;
VALUE_DRUM_NOTES : [\\] 'drums' [ \t\r\n]* '{' -> type(DRUMS), mode(MUSIC_MODE) ;
VALUE_CHORDS    : [\\] 'chordmode' [ \t\r\n]* '{' -> type(CHORD_MODE), mode(CHORD_MODE_NOTES) ;
VALUE_DRUMS     : [\\] 'drummode' [ \t\r\n]* '{' -> type(DRUM_MODE), mode(MUSIC_MODE) ;
VALUE_MARKUP    : [\\] 'markup' -> type(MARKUP), mode(MARKUP_HEAD_MODE) ;
VALUE_OVER      : '^' -> type(OVER) ;
VALUE_UNDER     : [-_] -> type(UNDER) ;
VALUE_WITH      : [\\] 'with' [ \t\r\n]* '{' -> type(WITH), pushMode(FIELDS_MODE) ;
VALUE_RELATIVE  : [\\] 'relative' -> type(RELATIVE) ;
VALUE_FIXED     : [\\] 'fixed' -> type(FIXED) ;
VALUE_TRANSPOSE : [\\] 'transpose' -> type(TRANSPOSE) ;
VALUE_RETROGRADE: [\\] 'retrograde' -> type(RETROGRADE) ;
VALUE_INVERSION : [\\] 'inversion' -> type(INVERSION) ;
VALUE_KEEP_TAG  : [\\] 'keepWithTag' -> type(KEEP_TAG) ;
VALUE_REMOVE_TAG: [\\] 'removeWithTag' -> type(REMOVE_TAG) ;
VALUE_UNFOLD_REPEATS: [\\] 'unfoldRepeats' -> type(UNFOLD_REPEATS) ;
VALUE_COMPRESS  : [\\] 'compressMMRests' -> type(COMPRESS) ;
VALUE_REPEAT    : [\\] 'repeat' -> type(REPEAT) ;
VALUE_TUPLET    : [\\] 'tuplet' -> type(TUPLET) ;
VALUE_TIMES     : [\\] 'times' -> type(TIMES) ;
VALUE_SCALED    : [\\] 'scaleDurations' -> type(SCALED) ;
VALUE_NEW       : [\\] 'new' -> type(NEW) ;
VALUE_CONTEXT   : [\\] 'context' -> type(CONTEXT) ;
VALUE_STAFF     : [S] 'taff' -> type(STAFF) ;
VALUE_DRUM_STAFF: [D] 'rumStaff' -> type(DRUM_STAFF) ;
VALUE_RHYTHMIC_STAFF: [R] 'hythmicStaff' -> type(RHYTHMIC_STAFF) ;
VALUE_TAB_STAFF : [T] 'abStaff' -> type(TAB_STAFF) ;
VALUE_DYNAMICS  : [D] 'ynamics' -> type(DYNAMICS) ;
VALUE_PIANO_STAFF: [P] 'ianoStaff' -> type(PIANO_STAFF) ;
VALUE_GRAND_STAFF: [G] 'randStaff' -> type(GRAND_STAFF) ;
VALUE_STAFF_GROUP: [S] 'taffGroup' -> type(STAFF_GROUP) ;
VALUE_CHOIR_STAFF: [C] 'hoirStaff' -> type(CHOIR_STAFF) ;
VALUE_CHORD_NAMES: [C] 'hordNames' -> type(CHORD_NAMES) ;
VALUE_FRET_BOARDS: [F] 'retBoards' -> type(FRET_BOARDS) ;
VALUE_LYRICS_LINE : [L] 'yrics' -> type(LYRICS) ;
VALUE_FIGURED_BASS : [F] 'iguredBass' -> type(FIGURED_BASS) ;
VALUE_VOICE     : [V] 'oice' -> type(VOICE) ;
VALUE_NULL_VOICE: [N] 'ullVoice' -> type(NULL_VOICE) ;
VALUE_DRUM_VOICE: [D] 'rumVoice' -> type(DRUM_VOICE) ;
VALUE_TAB_VOICE : [T] 'abVoice' -> type(TAB_VOICE) ;
VALUE_UNFOLD    : [u] 'nfold' -> type(UNFOLD) ;
VALUE_VOLTA     : [v] 'olta' -> type(VOLTA) ;
VALUE_NOTE      : NAME_OF_NOTE -> type(NOTE_NAME) ;
VALUE_UP        : ['] -> type(OCTAVE_UP) ;
VALUE_DOWN      : [,] -> type(OCTAVE_DOWN) ;
VALUE_NUMBER    : [0-9]+ -> type(NUMBER) ;
VALUE_FRACTION  : [0-9]+ '/' [0-9]+ -> type(FRACTION) ;
VALUE_HASH_NUMBER : FRET -> type(FRET) ;
VALUE_HASH_CODE : HASH_CODE -> type(HASH_CODE) ;
VALUE_EQUALS    : [=] -> type(EQUALS) ;
VALUE_BARE_NAME : [=] [ \t\r\n]* PLAIN_NAME -> type(BARE_NAME) ;
VALUE_STRING    : '"' ~["\\\r\n]* '"' -> type(STRING) ;
VALUE_WS        : [ \t\r\n]+ -> skip ;
VALUE_LINE_COMMENT     : LINE -> skip ;
VALUE_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
VALUE_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;
// What a variable cannot have; VariableTable.java refuses it
VALUE_REFUSED   : ( [\\] ( 'markuplist' | 'lyrics' | 'partCombine' | 'autoChange'
                | 'modalTranspose' | 'modalInversion' | 'addlyrics' ) | [\\] ~[a-zA-Z] | . )
                  -> mode(REFUSED_MODE) ;
VALUE_NAME      : [\\] PLAIN_NAME -> type(MUSIC_NAME), popMode ;

// Nothing after a refused one matters, as its error is the first
mode REFUSED_MODE;

REFUSED_REST    : . -> skip ;
