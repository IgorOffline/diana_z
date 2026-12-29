lexer grammar LunaLexer;

// A .luna file holds music: `music name { ... }` blocks and `score name << ... >>` scores
MUSIC       : 'music' ;
SCORE       : 'score' ;
LBRACE      : '{' -> pushMode(MUSIC_MODE) ;  // music d_major_scale { d4 e fis ... }
SIM_START   : '<<' -> pushMode(MUSIC_MODE) ;  // score minuet << \new Staff { ... } >>

// score waltz \header { title = "Little Waltz" composer = "Anna Example" } << ... >>
HEADER      : '\\header' [ \t\r\n]* '{' -> pushMode(FIELDS_MODE) ;

ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;

// Comments: % to the end of the line, or %{ ... %}, which ends at the first %}
LINE_COMMENT     : LINE -> skip ;
BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
UNCLOSED_COMMENT : OPEN_BLOCK '%'* ;  // LunaError.java refuses it
fragment LINE       : '%' ( ~[{\r\n] ~[\r\n]* )? ;
fragment OPEN_BLOCK : '%{' ( ~'%' | '%'+ ~[%}] )* ;  // up to its first %}

// Inside { ... } of a music block: notes, absolute octaves (d = D3, d' = D4) unless \relative
// or \fixed
mode MUSIC_MODE;

RBRACE      : '}' -> popMode ;
SIM_END     : '>>' -> popMode ;
// << { c'4 } \\ { e4 } >> inside music: two voices on one staff
VOICES_START : '<<' -> type(SIM_START), pushMode(MUSIC_MODE) ;
NEXT_VOICE  : '\\\\' ;
MUSIC_LBRACE: '{' -> pushMode(MUSIC_MODE) ;  // \repeat unfold 12 { ... } nests inside music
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
NEW         : '\\new' ;
STAFF       : 'Staff' ;
// \new DrumStaff \drummode { bd4 sn hh cymc }, or \drums { bd4 sn hh cymc }: a staff for drums,
// which have names instead of pitches
DRUM_STAFF  : 'DrumStaff' ;
DRUM_VOICE  : 'DrumVoice' ;  // One of several voices on such a staff
DRUM_MODE   : '\\drummode' [ \t\r\n]* '{' -> pushMode(MUSIC_MODE) ;
DRUMS       : '\\drums' [ \t\r\n]* '{' -> pushMode(MUSIC_MODE) ;
// \new Staff \with { instrumentName = "Violin" } { ... }
WITH        : '\\with' [ \t\r\n]* '{' -> pushMode(FIELDS_MODE) ;
// \new Staff { c'4 d } \addlyrics { Hel -- lo }: the words that are sung, one syllable a note
ADD_LYRICS  : '\\addlyrics' [ \t\r\n]* '{' -> pushMode(LYRICS_MODE) ;
// \new Voice = "alto" { \voiceTwo e'4 }: a voice with a name, for the lyrics of
// \new Lyrics \lyricsto "alto" { la }
VOICE       : 'Voice' ;
LYRICS      : 'Lyrics' ;
LYRICS_TO   : '\\lyricsto' [ \t\r\n]* '"' ~["\\\r\n]* '"' [ \t\r\n]* '{' -> pushMode(LYRICS_MODE) ;
// The first of several voices has its stems up, the second one down, and so on
VOICE_NUMBER : '\\voice' ( 'One' | 'Two' | 'Three' | 'Four' ) ;
// \change Staff = "left": the notes from here on are on the staff \new Staff = "left" { ... }
CHANGE      : '\\change' ;
// \new PianoStaff << \new Staff { ... } \new Staff { ... } >>
PIANO_STAFF : 'PianoStaff' ;
GRAND_STAFF : 'GrandStaff' ;  // The same, such as for a harp or an organ
STAFF_GROUP : 'StaffGroup' ;  // Several staves with a bracket in front, such as those of strings
CHOIR_STAFF : 'ChoirStaff' ;  // The same, but its barlines leave room for the words that are sung
// \new ChordNames \chordmode { c1 g:7 }, or \chords { c1 g:7 }: the names of chords over the
// staff after them, whose chords are played too
CHORD_NAMES : 'ChordNames' ;
CHORD_MODE  : '\\chordmode' [ \t\r\n]* '{' -> pushMode(CHORD_MODE_NOTES) ;
CHORDS      : '\\chords' [ \t\r\n]* '{' -> pushMode(CHORD_MODE_NOTES) ;
BREAK       : '\\break' ;  // \break, at the end of a bar: the next one starts a new line
PAGE_BREAK  : '\\pageBreak' ;  // the same, but it starts a new page too
BREATHE     : '\\breathe' ;  // c4 \breathe d has a comma between the notes
CAESURA     : '\\caesura' ;  // c4 \caesura d has two strokes there, for a sudden pause
BAR         : '\\bar' ;  // \bar "||" is a barline of two lines
SECTION     : '\\section' ;  // The same as \bar "||", where a part of the piece ends
SECTION_LABEL : '\\sectionLabel' ;  // \sectionLabel "Trio": words over where a part starts
FINE        : '\\fine' ;  // Where the music ends, the last time it gets there
// \volta 2 \fine \volta 1 { e4 }: what is only played in these passes of a \repeat segno
IN_PASSES   : '\\volta' ;
CLEF        : '\\clef' ;
CLEF_NAME   : 'treble' | 'violin' | 'french' | 'soprano' | 'mezzosoprano' | 'alto' | 'tenor'
            | 'baritone' | 'varbaritone' | 'bass' | 'subbass' | 'percussion' | 'varpercussion' ;
OTTAVA      : '\\ottava' ;  // \ottava 1 writes the notes after it an octave lower, under an 8
// \stemUp, \slurDown, \tieNeutral: where the stems, slurs or ties are from here on; \dynamicUp has
// p, \< and so on over the staff, as in songs with their words under it, and \tupletUp the numbers
// and brackets of the tuplets that start after it over their notes
DIRECTION   : '\\' ( 'stem' | 'slur' | 'tie' | 'phrasingSlur' | 'textSpanner'
              | 'dynamic' | 'tuplet' )
              ( 'Up' | 'Down' | 'Neutral' ) ;
// How the slurs, ties or phrasing slurs that start from here on are drawn: \slurHalfDashed has the
// first half in dashes, and \slurHalfSolid the second one
CURVE_STYLE : '\\' ( 'slur' | 'tie' | 'phrasingSlur' )
              ( 'Solid' | 'Dashed' | 'Dotted' | 'HalfDashed' | 'HalfSolid' ) ;
// From \autoBeamOff on only [ and ] make beams, as in songs, where each syllable has its own flag
AUTO_BEAM   : '\\autoBeam' ( 'Off' | 'On' ) ;
// How each \arpeggio from here on is drawn: with an arrow, or as a bracket or parenthesis instead
ARPEGGIO_SHAPE : '\\arpeggio' ( 'ArrowUp' | 'ArrowDown' | 'Bracket' | 'Parenthesis' | 'Normal' ) ;
// From \xNotesOn on the heads of notes are an x, as for words that are spoken, and from
// \harmonicsOn on they are diamonds; \deadNotesOn is the same as \xNotesOn, for muted strings;
// from \improvisationOn on they are slashes without accidentals, for a rhythm to improvise on
HEAD_SHAPE  : '\\' ( 'xNotes' | 'deadNotes' | 'harmonics' | 'improvisation' ) ( 'On' | 'Off' ) ;
// \xNote c4 is an x for one note, chord or { }, and in <\xNote c e>4 for one note of a chord;
// \deadNote is the same
CROSS       : '\\xNote' | '\\deadNote' ;
// \hide c4 has an empty place for its head, but its stem and all else, and in <\hide c e>4 only one
// note of a chord has that
HIDE_HEAD   : '\\hide' ;
// From \tiny on notes and rests and their signs are smaller, up to a \normalsize; after a \once
// only at the next note or rest
SIZE        : ( '\\once' [ \t\r\n]+ )?
              '\\' ( 'teeny' | 'tiny' | 'small' | 'normalsize' | 'large' | 'huge' ) ;
// From \omit Stem on notes have no stems, up to an \undo \omit Stem; HandDirection.java refuses the
// names of other signs
OMIT        : ( '\\' ( 'once' | 'undo' ) [ \t\r\n]+ )? '\\omit' [ \t\r\n]+ [a-zA-Z.]+ ;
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
// "Allegro", on one line; SymbolReader.java refuses what cannot be drawn, such as a backslash
STRING          : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' ;
UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* ;  // LunaError.java refuses it
// d, fis (sharp), bes (flat), fisis and beses (double); es and as are short for ees and aes
NOTE_NAME   : [a-g] ( 'isis' | 'is' | 'eses' | 'es' )? | [ae] ( 'ses' | 's' ) ;
// The drums and cymbals of a drum set, each with a short name and a long one; DrumReader.java says
// what they are, and ItemReader.java refuses them outside of a \drummode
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
            | 'cb' | 'cowbell' | 'vibs' | 'vibraslap' ;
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
LINE_START  : '\\startTextSpan' ;
LINE_END    : '\\stopTextSpan' ;
BEAM_START  : '[' ;  // c8[ d e] has one beam, whatever the time signature is
BEAM_END    : ']' ;
TREMOLO     : ':' ;  // c4:16 is struck again and again, as four sixteenths
// The three pedals of a piano: in c4\sustainOn d e\sustainOff c and d ring on until e;
// in c4\sostenutoOn d e\sostenutoOff only c does; in c4\unaCorda d e\treCorde c and d are softer
PEDAL_DOWN  : '\\' ( 'sustainOn' | 'sostenutoOn' | 'unaCorda' ) ;
PEDAL_UP    : '\\' ( 'sustainOff' | 'sostenutoOff' | 'treCorde' ) ;
// c4\cresc d e\! is the same as c4\< d e\!, but with cresc. written under it
HAIRPIN_WORD : '\\' ( 'cresc' | 'decresc' | 'dim' ) ;
NO_BEAM     : '\\noBeam' ;  // c8\noBeam keeps its flag
// c4\p is soft from there on, and in c4\sfz only the c is suddenly loud
DYNAMIC     : '\\' ( 'ppppp' | 'pppp' | 'ppp' | 'pp' | 'p' | 'mp' | 'mf' | 'f' | 'ff' | 'fff'
            | 'ffff' | 'fffff' | 'sf' | 'sfz' | 'fz' | 'rfz' | 'fp' | 'sfp' ) ;
BREVE       : '\\breve' ;  // c\breve lasts as long as two whole notes
LONGA       : '\\longa' ;  // and c\longa as long as four
NUMBER      : [0-9]+ ;  // a duration (1 2 4 to 256), a repeat count, or beats a minute
BAR_CHECK   : '|' ;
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
// c4\fermata is held for as long as the musicians like, c4\shortfermata not so long, and the others
// even longer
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
// own; MarkupReader.java reads the styles before the first words or brace
MARKUP_WORDS  : '\\markup' MARKUP_STYLES ( '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"'
              | ~[ \t\r\n{}"%\\]+ ) ;
MARKUP_START  : '\\markup' MARKUP_STYLES '{' -> pushMode(MARKUP_MODE) ;
fragment MARKUP_STYLES : ( [ \t\r\n]* '\\' [a-zA-Z\-]+ )* [ \t\r\n]* ;
// \parenthesize c4, for a note that may be left out or is hardly heard
PITCHED_TRILL : '\\pitchedTrill' ;  // \pitchedTrill c4\startTrillSpan es d\stopTrillSpan
PARENTHESIZE  : '\\parenthesize' ;
// \melody or \slow_part: the notes of music melody { ... } and music slow_part { ... }, defined
// before it; LunaError.java refuses a name without such music
MUSIC_NAME    : '\\' [a-z]+ ( '_' [a-z]+ )* ;
// Any other word: cd is not c and then d, and \relativec is not \relative c;
// LunaError.java refuses it
WORD        : '\\'? [a-zA-Z]+ ;
CRESCENDO   : '\\<' ;  // c4\< d e\! gets louder from c to e, and \> softer
DECRESCENDO : '\\>' ;
HAIRPIN_END : '\\!' ;
MUSIC_WS    : [ \t\r\n]+ -> skip ;
// The same comments as outside of the music
MUSIC_LINE_COMMENT     : LINE -> skip ;
MUSIC_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
MUSIC_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside the { ... } of a \header or \with: names, each with words, such as title = "Little Waltz"
mode FIELDS_MODE;

// Not in quotes, so that errors say '}' and '=' for those of the music
FIELDS_END      : [}] -> type(RBRACE), popMode ;
FIELD_EQUALS    : [=] -> type(EQUALS) ;
FIELD_STRING    : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
FIELD_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
// Anything else, also with braces of its own, so that Java can say what is wrong with it
FIELD           : ~[ \t\r\n{}="%]+ ;
FIELD_LBRACE    : [{] -> type(FIELD), pushMode(FIELDS_MODE) ;
FIELDS_WS       : [ \t\r\n]+ -> skip ;
FIELDS_LINE_COMMENT     : LINE -> skip ;
FIELDS_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
FIELDS_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside \addlyrics { ... } or \lyricsto "alto" { ... }: Twin -- kle has a hyphen between its
// syllables, Ah __ a line under the notes that it is held for, _ skips a note, and a_b or "a b" is
// one syllable with a space
mode LYRICS_MODE;

LYRICS_END      : [}] -> type(RBRACE), popMode ;
HYPHEN          : '--' ;
EXTENDER        : '__' ;
LYRICS_SKIP     : '_' ;
LYRICS_STRING   : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
LYRICS_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
// \set stanza = "1.": the number of a verse, in front of the syllable after it
VERSE_NUMBER    : '\\set' [ \t\r\n]+ 'stanza' [ \t\r\n]* '=' ;
SYLLABLE        : ~[ \t\r\n{}"%\\0-9]+ ;
// A command, a number or braces; LunaError.java refuses it
LYRICS_OTHER    : '\\' [a-zA-Z]* | [0-9]+ ;
LYRICS_LBRACE   : [{] -> type(LYRICS_OTHER), pushMode(LYRICS_MODE) ;
LYRICS_WS       : [ \t\r\n]+ -> skip ;
LYRICS_LINE_COMMENT     : LINE -> skip ;
LYRICS_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
LYRICS_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside \markup { ... }: words, with or without quotes, commands such as \bold for what is right
// after them, and braces around several words
mode MARKUP_MODE;

MARKUP_END      : [}] -> type(RBRACE), popMode ;
MARKUP_LBRACE   : [{] -> pushMode(MARKUP_MODE) ;
MARKUP_COMMAND  : '\\' [a-zA-Z\-]* ;
MARKUP_STRING   : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* '"' -> type(STRING) ;
MARKUP_UNCLOSED_STRING : '"' ( ~["\\\r\n] | '\\' ~[\r\n] )* -> type(UNCLOSED_STRING) ;
MARKUP_WORD     : ~[ \t\r\n{}"%\\]+ ;
MARKUP_WS       : [ \t\r\n]+ -> skip ;
MARKUP_LINE_COMMENT     : LINE -> skip ;
MARKUP_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
MARKUP_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;

// Inside \chordmode { ... }: c1 is a C major chord, g4:7 a seventh chord on G, a:m/c an A minor
// one with C in the bass, and fis:m7.5- a half-diminished one; r is no chord, and s nothing at all
mode CHORD_MODE_NOTES;

CHORDS_END      : [}] -> type(RBRACE), popMode ;
CHORD_ROOT      : ( [a-g] ( 'isis' | 'is' | 'eses' | 'es' )? | [ae] ( 'ses' | 's' ) ) -> type(NOTE_NAME) ;
CHORD_REST      : 'r' -> type(REST) ;
CHORD_SKIP      : 's' -> type(SKIP_REST) ;
CHORD_NUMBER    : [0-9]+ -> type(NUMBER) ;
CHORD_BREVE     : '\\breve' -> type(BREVE) ;
CHORD_LONGA     : '\\longa' -> type(LONGA) ;
CHORD_DOT       : '.' -> type(DOT) ;
CHORD_UP        : '\'' -> type(OCTAVE_UP) ;
CHORD_DOWN      : ',' -> type(OCTAVE_DOWN) ;
CHORD_BAR_CHECK : '|' -> type(BAR_CHECK) ;
// :m7 after the root and its length; ChordReader.java says which ones Luna has
CHORD_KIND      : ':' [a-z0-9.+\-]* ;
// /e has E in the bass, and /+e adds it under the chord
CHORD_BASS      : '/' '+'? ( [a-g] ( 'isis' | 'is' | 'eses' | 'es' )? | [ae] ( 'ses' | 's' ) ) ;
// Anything else; LunaError.java refuses it
CHORD_OTHER     : '\\' [a-zA-Z]* | ~[ \t\r\n}%] ;
CHORD_WS        : [ \t\r\n]+ -> skip ;
CHORD_LINE_COMMENT     : LINE -> skip ;
CHORD_BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
CHORD_UNCLOSED_COMMENT : OPEN_BLOCK '%'* -> type(UNCLOSED_COMMENT) ;
