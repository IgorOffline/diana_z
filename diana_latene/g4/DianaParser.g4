parser grammar DianaParser;

options { tokenVocab = DianaLexer; }

file      : function* EOF ;
function  : header DI statement* DO end=ID ;
header    : name=ID                   # plainHeader
          | GFX_MAIN AS title=ID      # gfxHeader   // gfx_main as gfx ... do main
          | GFX_SLIDE AS title=ID     # slideHeader // gfx_slide as circles ... do circles
          ;

statement : call | valDecl | ifStmt ;
valDecl   : VAL ID TO expr ;
ifStmt    : IF cond DI statement* DO IF ;

// call gfx_close_after with ms: 1_250_u32 with di ... do gfx_close_after: a call can take a block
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
