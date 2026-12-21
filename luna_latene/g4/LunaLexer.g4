lexer grammar LunaLexer;

// A .luna file holds music: `music name { ... }` blocks and `score name << ... >>` scores
MUSIC       : 'music' ;
SCORE       : 'score' ;
LBRACE      : '{' -> pushMode(MUSIC_MODE) ;  // music d_major_scale { d4 e fis ... }
SIM_START   : '<<' -> pushMode(MUSIC_MODE) ;  // score practice << \new Staff { ... } >>

ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;

// Inside { ... } of a music block: notes, absolute octaves (d = D3, d' = D4) unless \relative
mode MUSIC_MODE;

RBRACE      : '}' -> popMode ;
SIM_END     : '>>' -> popMode ;
MUSIC_LBRACE: '{' -> pushMode(MUSIC_MODE) ;  // \repeat unfold 12 { ... } nests inside music
REPEAT      : '\\repeat' ;
UNFOLD      : 'unfold' ;
RELATIVE    : '\\relative' ;
NEW         : '\\new' ;
STAFF       : 'Staff' ;
CLEF        : '\\clef' ;
CLEF_NAME   : 'treble' | 'bass' | 'alto' | 'tenor' ;  // alto and tenor are lexed so they get a clear error
KEY         : '\\key' ;
MAJOR       : '\\major' ;
MINOR       : '\\minor' ;
TIME        : '\\time' ;
SLASH       : '/' ;
NOTE_NAME   : [a-g] ( 'isis' | 'is' | 'eses' | 'es' | 'ses' | 's' )? ;  // d, fis (sharp); flats are lexed so they get a clear error
REST        : 'r' ;
OCTAVE_UP   : '\'' ;
OCTAVE_DOWN : ',' ;
DOT         : '.' ;  // d4. is a dotted quarter
TIE         : '~' ;  // d2~ d4 holds the d on
NUMBER      : [0-9]+ ;  // a duration (1 2 4 8 16) or a repeat count
BAR_CHECK   : '|' ;
MUSIC_WS    : [ \t\r\n]+ -> skip ;
