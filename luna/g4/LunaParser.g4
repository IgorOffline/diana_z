parser grammar LunaParser;

options { tokenVocab = LunaLexer; }

file      : ( music | score )* EOF ;

music     : MUSIC name=ID LBRACE event* RBRACE ;  // music d_major_scale { d4 e fis g a b cis' }
event     : note | chord | rest | barCheck | tempo | keySignature | clef | timeSignature
          | repeat | endings | relative | triplet ;
// A missing length repeats the one before it, so a staff or music block starts with a length
note      : pitch length? mark* ;
chord     : CHORD_START pitch+ CHORD_END length? mark* ;  // <c e g>4
pitch     : NOTE_NAME octave* ;  // fis'
length    : duration=NUMBER DOT* ;  // 4, 4. or 4..
octave    : OCTAVE_UP | OCTAVE_DOWN ;
rest      : REST length? mark* ;  // r4\p; slurs, ties and articulations get a clear error
// After the length, in any order
mark      : TIE | SLUR_START | SLUR_END | DYNAMIC | CRESCENDO | DECRESCENDO | HAIRPIN_END
          | FERMATA | articulation ;
articulation : STACCATO | STACCATISSIMO | TENUTO | PORTATO | ACCENT | MARCATO ;
barCheck  : BAR_CHECK ;
tempo     : TEMPO beat=length EQUALS perMinute=NUMBER ;  // \tempo 4. = 60
score     : SCORE name=ID SIM_START staff+ SIM_END ;  // staves played at the same time
staff     : NEW STAFF MUSIC_LBRACE ( setting | tempo )* event* RBRACE ;
setting   : clef | keySignature | timeSignature | pickup ;
clef      : CLEF CLEF_NAME ;  // \clef bass, also between events
keySignature : KEY NOTE_NAME scale=( MAJOR | MINOR ) ;  // \key d \major, also between events
timeSignature : TIME FRACTION ;  // \time 4/4, also at the start of a later bar
pickup    : PARTIAL length ;  // \partial 4
// Each note in the octave nearest the one before
relative  : RELATIVE ( start=NOTE_NAME octave* )? MUSIC_LBRACE event* RBRACE ;
// Played `times` times in a row; unfold writes it out as often, and volta has repeat signs
repeat    : REPEAT kind=( UNFOLD | VOLTA ) times=NUMBER MUSIC_LBRACE event* RBRACE ;
// \alternative { { d4 } { e4 } }: a first and a second ending, right after a repeat or last in it
endings   : ALTERNATIVE MUSIC_LBRACE ending* RBRACE ;
ending    : MUSIC_LBRACE event* RBRACE ;
// Three notes in the time of two; any other fraction gets a clear error
triplet   : TUPLET FRACTION MUSIC_LBRACE event* RBRACE ;  // \tuplet 3/2 { c8 d e }
