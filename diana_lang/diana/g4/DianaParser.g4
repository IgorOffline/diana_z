parser grammar DianaParser;

options { tokenVocab = DianaLexer; }

file      : function* EOF ;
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
