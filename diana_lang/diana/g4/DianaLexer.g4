lexer grammar DianaLexer;

// A .diana file holds programs: functions of val and call statements; music is written in .luna

CALL        : 'call' ;
DI          : 'di' ;
DO          : 'do' ;
VAL         : 'val' ;
TO          : 'to' ;
AS          : 'as' ;
WITH        : 'with' ;
COLON       : ':' ;
COMMA       : ',' ;

STR : '"' [a-z0-9_]* '"_str' ;  // e.g. "lorem_ipsum"_str
INT : [0-9]+ ( '_' [0-9]+ )* '_' [iu] ( '8' | '16' | '32' | '64' | '128' | 'size' ) ;
FLT : [0-9]+ ( '_' [0-9]+ )* 'd' [0-9]+ '_f' ( '32' | '64' ) ;  // `d` is the decimal point: 30d0_f32 = 30.0
ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;
