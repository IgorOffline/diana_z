lexer grammar LunaLexer;

// A .luna file holds music: `music name { ... }` blocks and `score name << ... >>` scores
MUSIC       : 'music' ;
SCORE       : 'score' ;
LBRACE      : '{' -> pushMode(MUSIC_MODE) ;  // music d_major_scale { d4 e fis ... }
SIM_START   : '<<' -> pushMode(MUSIC_MODE) ;  // score practice << \new Staff { ... } >>

ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;

// Comments: % to the end of the line, or %{ ... %}, which ends at the first %}
LINE_COMMENT     : LINE -> skip ;
BLOCK_COMMENT    : OPEN_BLOCK '%'+ '}' -> skip ;
UNCLOSED_COMMENT : OPEN_BLOCK '%'* ;  // LunaError.java refuses it
fragment LINE       : '%' ( ~[{\r\n] ~[\r\n]* )? ;
fragment OPEN_BLOCK : '%{' ( ~'%' | '%'+ ~[%}] )* ;  // up to its first %}

// Inside { ... } of a music block: notes, absolute octaves (d = D3, d' = D4) unless \relative
mode MUSIC_MODE;

RBRACE      : '}' -> popMode ;
SIM_END     : '>>' -> popMode ;
MUSIC_LBRACE: '{' -> pushMode(MUSIC_MODE) ;  // \repeat unfold 12 { ... } nests inside music
REPEAT      : '\\repeat' ;
UNFOLD      : 'unfold' ;
VOLTA       : 'volta' ;
ALTERNATIVE : '\\alternative' ;
RELATIVE    : '\\relative' ;
NEW         : '\\new' ;
STAFF       : 'Staff' ;
CLEF        : '\\clef' ;
CLEF_NAME   : 'treble' | 'bass' | 'alto' | 'tenor' ;
KEY         : '\\key' ;
MAJOR       : '\\major' ;
MINOR       : '\\minor' ;
TIME        : '\\time' ;
TUPLET      : '\\tuplet' ;
FRACTION    : [0-9]+ '/' [0-9]+ ;  // 4/4 or 3/2, without spaces
PARTIAL     : '\\partial' ;  // \partial 4: a pickup of a quarter comes before the first bar
TEMPO       : '\\tempo' ;  // \tempo 4 = 90: from here on there are 90 quarters in a minute
EQUALS      : '=' ;
// d, fis (sharp), bes (flat), fisis and beses (double); es and as are short for ees and aes
NOTE_NAME   : [a-g] ( 'isis' | 'is' | 'eses' | 'es' )? | [ae] ( 'ses' | 's' ) ;
REST        : 'r' ;
OCTAVE_UP   : '\'' ;
OCTAVE_DOWN : ',' ;
DOT         : '.' ;  // d4. is a dotted quarter
TIE         : '~' ;  // d2~ d4 holds the d on
SLUR_START  : '(' ;  // c4( d e) joins the three notes with a slur
SLUR_END    : ')' ;
DYNAMIC     : '\\' ( 'ppp' | 'pp' | 'p' | 'mp' | 'mf' | 'f' | 'ff' | 'fff' ) ;  // c4\p is soft
NUMBER      : [0-9]+ ;  // a duration (1 2 4 8 16), a repeat count or how many a minute
BAR_CHECK   : '|' ;
CHORD_START : '<' ;  // <c e g>4 is three notes at the same time
CHORD_END   : '>' ;
// c4-. is short, c4-> is struck harder: each has a short name and a long one, as in LilyPond
STACCATO      : '-.' | '\\staccato' ;
STACCATISSIMO : '-!' | '\\staccatissimo' ;
TENUTO        : '--' | '\\tenuto' ;
PORTATO       : '-_' | '\\portato' ;
ACCENT        : '->' | '\\accent' ;
MARCATO       : '-^' | '\\marcato' ;
FERMATA       : '\\fermata' ;  // c4\fermata is held for as long as the musicians like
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
