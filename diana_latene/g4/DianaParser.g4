parser grammar DianaParser;

options { tokenVocab = DianaLexer; }

file      : ( function | def | valDecl )* EOF ;  // a val out here is shared by what is below it
function  : header DI statement* DO end=ID ;
header    : title=ID                  # plainHeader
          | GFX_MAIN AS title=ID      # gfxHeader   // gfx_main as gfx ... do main
          | GFX_SLIDE AS title=ID     # slideHeader // gfx_slide as circles ... do circles
          ;

// def divide_fn: dividend_i32, divisor_i32 ret quotient_i32, remainder_i32 di ... do def
def        : DEF title=( FN | ID ) COLON params=typedNames? ( RET rets=typedNames? )?
             DI statement* DO end=DEF ;
typedNames : typedName ( COMMA typedName )* ;
typedName  : ID ;  // dividend_i32

statement : call | fnCall | valDecl | setStmt | ifStmt | whileStmt | forStmt | retStmt ;

valDecl   : ( VAL | VAR ) names TO calculation ;  // a val stays the same, a var can be set again
setStmt   : SET names TO calculation ;
names     : name ( COMMA name )* ;  // more than one only for a function that gives back as many

ifStmt    : IF cond DI statement* DO IF elseBlock? ;
elseBlock : ELSE DI statement* DO ELSE ;
whileStmt : WHILE question DI statement* DO WHILE ;
forStmt   : FOR name FROM from=value TO to=value DI statement* DO FOR ;  // without `to` itself

// ret quotient, remainder: last gives back quotient, and the val last as the remainder
retStmt   : RET ( retValue ( COMMA retValue )* )? ;
retValue  : slot=ID ( COLON val=ID )? ;

cond      : GFX_KEY EQ key=ID  # keyDownCond   // gfx_key eq key_w
          | question           # questionCond
          ;
question  : value | operation ;  // ready_bool, or less count_i32 5_i32

// math_add 1_i32 2_i32 then math_mul 3_i32: each then goes on with the answer so far
calculation : ( value | operation | fnCall ) ( THEN operation )* ;
operation   : op=( ID | EQ ) value* ;  // the ones there are, are in DianaOperations.java

// divide_fn: 17_i32, 5_i32, or by name: divide_fn: divisor: 5_i32, dividend: 17_i32
fnCall : FN COLON ( fnArg ( COMMA fnArg )* )? ;
fnArg  : ( title=ID COLON )? value ;

// call gfx_close_after with ms: 1_250_u32 with di ... do gfx_close_after: a call can take a block
call : CALL title=( ID | FN ) ( WITH args )? ( WITH DI statement* DO end=ID )? ;
args : arg ( COMMA arg )* ;
arg  : title=ID COLON value ;

value : ( STR | EMPTY_STR )  # strValue
      | NUM  # numValue
      | ( TRUE | FALSE )  # boolValue
      | HEX  # hexValue
      | ID   # readValue   // number_i32: a val is read with its type
      ;

// The words are here to be refused with a clear error, in DianaNames.java
name : ID | FN | CALL | DEF | RET | DI | DO | IF | ELSE | WHILE | FOR | FROM | EQ | VAL | VAR | SET | TO | THEN | AS | WITH ;
