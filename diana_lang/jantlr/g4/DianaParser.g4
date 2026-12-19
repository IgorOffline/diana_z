parser grammar DianaParser;

options { tokenVocab = DianaLexer; }

file      : ( function | music | score )* EOF ;
function  : name=ID DI statement* DO end=ID ;

statement : call | valDecl ;
valDecl   : VAL ID TO expr ;

call : CALL name=ID ( WITH args )? ;
args : arg ( COMMA arg )* ;
arg  : name=ID COLON value=expr ;

expr : expr AS type=ID  # castExpr
     | STR  # strExpr
     | INT  # intExpr
     | FLT  # floatExpr
     | ID   # idExpr
     ;

music     : MUSIC name=ID LBRACE event* RBRACE ;  // music d_major_scale { d4 e fis g a b cis' }
event     : note | rest | barCheck | repeat | relative ;
note      : NOTE_NAME octave* length? TIE? ;  // a missing length repeats the previous one (a quarter at first)
length    : duration=NUMBER DOT* ;  // 4, 4. or 4..
octave    : OCTAVE_UP | OCTAVE_DOWN ;
rest      : REST length? ;
barCheck  : BAR_CHECK ;
score     : SCORE name=ID SIM_START staff+ SIM_END ;  // staves played at the same time
staff     : NEW STAFF MUSIC_LBRACE setting* event* RBRACE ;
setting   : clef | keySignature | timeSignature ;
clef      : CLEF CLEF_NAME ;  // \clef bass
keySignature : KEY NOTE_NAME scale=( MAJOR | MINOR ) ;  // \key d \major
timeSignature : TIME beats=NUMBER SLASH beat=NUMBER ;  // \time 7/4
relative  : RELATIVE ( start=NOTE_NAME octave* )? MUSIC_LBRACE event* RBRACE ;  // each note in the octave nearest the one before
repeat    : REPEAT UNFOLD times=NUMBER MUSIC_LBRACE event* RBRACE ;  // played and drawn `times` times in a row
