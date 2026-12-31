parser grammar DianaParser;

options { tokenVocab = DianaLexer; }

file      : items EOF ;
// A val out here is shared by what is below it
items     : ( function | def | valDecl | expectFail )* ;

// expect_fail "..."_str di ... do expect_fail: a small file of its own, which has to go wrong
expectFail : EXPECTED DI items DO end=EXPECT_FAIL ;

// A .dini file
settingFile : section* EOF ;
section     : SECTION setting* ;
setting     : title=ID COLON ( operation | value ) ;  // the only operation here is ara_new

function  : header DI statement* DO end=ID ;
header    : title=ID                  # plainHeader
          | GFX_MAIN AS title=ID      # gfxHeader   // gfx_main as gfx ... do main
          | GFX_SLIDE AS title=ID     # slideHeader // gfx_slide as circles ... do circles
          ;

// def divide_fn: dividend_i32, divisor_i32 ret quotient_i32, remainder_i32 di ... do def
def        : DEF title=( FN | ID ) COLON params=typedNames? ( RET rets=typedNames? )?
             DI statement* DO end=DEF ;
typedNames : typedName ( COMMA typedName )* ;
typedName  : ID ;  // dividend_i32, numbers_ara_i32 or found_i32?

statement : call | fnCall | valDecl | setStmt | ifStmt | whileStmt | forStmt | retStmt
          | assertStmt ;

valDecl   : ( VAL | VAR ) names TO calculation ;  // a val stays the same, a var can be set again
setStmt   : SET names TO calculation ;
names     : name ( COMMA name )* ;  // more than one only for a function that gives back as many

ifStmt    : IF cond DI statement* DO IF elseIf* elseBlock? ;
elseIf    : ELSE IF cond DI statement* DO ELSE IF ;  // only when nothing before it was true
elseBlock : ELSE DI statement* DO ELSE ;
whileStmt : WHILE question DI statement* DO WHILE ;
// for index from 0_u32 to 3_u32: 0, 1 and 2, without 3; for prime from primes_ara_i32: each value
forStmt   : FOR name FROM from=value ( TO to=value )? DI statement* DO FOR ;

// ret quotient, remainder: last gives back quotient, and the val last as the remainder
retStmt   : RET ( retValue ( COMMA retValue )* )? ;
retValue  : slot=ID ( COLON val=ID )? ;

// assert sum is 5_i32, assert primes_ara is 2_i32 3_i32, assert found? is no_i32
assertStmt : ASSERT name IS value+ ;

cond      : GFX_KEY IS key=ID  # keyDownCond   // gfx_key is key_w
          | question           # questionCond
          ;
question  : SO source TO name  # soQuestion   // so found_i32? to number: only when it is there
          | value              # valueQuestion      // ready_bool
          | operation          # operationQuestion  // less count_i32 5_i32, or no found_i32?
          ;
source    : value | operation | fnCall ;

// math_add 1_i32 2_i32 then math_mul 3_i32: each then goes on with the answer so far
calculation : ( value ( ELSE fallback )? | operation | fnCall ) ( THEN operation )* ;
fallback    : value | fnCall | retStmt ;  // found_i32? else 0_i32: for when it is missing
operation   : op=( ID | SO | NO ) value* ;  // DianaOperation.java lists them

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
      | ID   # readValue   // number_i32: a val is read with its type; no_i32 is a missing one
      ;

// The words are here to be refused with a clear error, in DianaName.java
name : ID | FN | CALL | DEF | RET | DI | DO | IF | ELSE | WHILE | FOR | FROM | VAL | VAR
     | SET | TO | THEN | AS | WITH | SO | NO | ASSERT | IS | EXPECT_FAIL ;
