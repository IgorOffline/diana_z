lexer grammar DianaLexer;

// A .diana file holds programs: functions of val, call and if statements,
// and gfx windows that draw and listen to the keyboard; music is written in .luna

CALL        : 'call' ;
DI          : 'di' ;
DO          : 'do' ;
IF          : 'if' ;
EQ          : 'eq' ;
VAL         : 'val' ;
TO          : 'to' ;
AS          : 'as' ;
WITH        : 'with' ;
GFX_MAIN    : 'gfx_main' ;
GFX_SLIDE   : 'gfx_slide' ;
GFX_KEY     : 'gfx_key' ;
COLON       : ':' ;
COMMA       : ',' ;

STR : '"' [a-z0-9_]* '"_str' ;  // e.g. "lorem_ipsum"_str
INT : [0-9]+ ( '_' [0-9]+ )* '_' [iu] ( '8' | '16' | '32' | '64' | '128' | 'size' ) ;
FLT : [0-9]+ ( '_' [0-9]+ )* 'd' [0-9]+ '_f' ( '32' | '64' ) ;  // `d` is the decimal point: 30d0_f32 = 30.0
HEX : '"' HX HX HX HX HX HX '"_hex' ;  // an rgb color, e.g. "CBA6F7"_hex
fragment HX : [0-9A-F] ;
ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;
