grammar Diana;

file      : function* EOF ;
function  : header DI statement* DO end=ID ;
header    : name=ID                   # plainHeader
          | GFX_MAIN AS title=ID      # gfxHeader
          ;

statement : call | valDecl | ifStmt ;
valDecl   : VAL ID TO expr ;
ifStmt    : IF cond DI statement* DO IF ;

call : CALL name=ID ( WITH args )? ( WITH DI statement* DO end=ID )? ;
args : arg ( COMMA arg )* ;
arg  : name=ID COLON value=expr ;

cond : GFX_KEY EQ key=ID   # keyDownCond   // gfx_key eq key_w
     ;

expr : expr AS type=ID  # castExpr
     | STR  # strExpr
     | INT  # intExpr
     | FLT  # floatExpr
     | HEX  # hexExpr
     | ID   # idExpr
     ;

CALL        : 'call' ;
DI          : 'di' ;
DO          : 'do' ;
IF          : 'if' ;
EQ          : 'eq' ;
VAL         : 'val' ;
TO          : 'to' ;
GFX_MAIN    : 'gfx_main' ;
GFX_KEY     : 'gfx_key' ;
AS          : 'as' ;
WITH        : 'with' ;
COLON       : ':' ;
COMMA       : ',' ;

STR : '"' [a-z0-9_]* '"_str' ;  // e.g. "lorem_ipsum"_str
INT : [0-9]+ ( '_' [0-9]+ )* '_' [iu] ( '8' | '16' | '32' | '64' | '128' | 'size' ) ;
FLT : [0-9]+ ( '_' [0-9]+ )* 'd' [0-9]+ '_f' ( '32' | '64' ) ;  // `d` is the decimal point: 30d0_f32 = 30.0
HEX : '"' HX HX HX HX HX HX '"_hex' ;  // rgb colour, e.g. "CBA6F7"_hex
fragment HX : [0-9A-F] ;
ID  : [a-z_] [a-z0-9_]* ;
WS  : [ \t\r\n]+ -> skip ;
