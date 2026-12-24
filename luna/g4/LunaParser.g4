parser grammar LunaParser;

options { tokenVocab = LunaLexer; }

file      : ( music | score )* EOF ;

music     : MUSIC name=ID LBRACE event* RBRACE ;  // music d_major_scale { d4 e fis g a b cis' }
event     : note | rest | barCheck | repeat | relative ;
// A missing length repeats the one before it, so a staff or music block starts with a length
note      : NOTE_NAME octave* length? TIE? ;
length    : duration=NUMBER DOT* ;  // 4, 4. or 4..
octave    : OCTAVE_UP | OCTAVE_DOWN ;
rest      : REST length? ;
barCheck  : BAR_CHECK ;
score     : SCORE name=ID SIM_START staff+ SIM_END ;  // staves played at the same time
staff     : NEW STAFF MUSIC_LBRACE setting* event* RBRACE ;
setting   : clef | keySignature | timeSignature ;
clef      : CLEF CLEF_NAME ;  // \clef bass
keySignature : KEY NOTE_NAME scale=( MAJOR | MINOR ) ;  // \key d \major
timeSignature : TIME beats=NUMBER SLASH beat=NUMBER ;  // \time 4/4
// Each note in the octave nearest the one before
relative  : RELATIVE ( start=NOTE_NAME octave* )? MUSIC_LBRACE event* RBRACE ;
// Played and drawn `times` times in a row
repeat    : REPEAT UNFOLD times=NUMBER MUSIC_LBRACE event* RBRACE ;
