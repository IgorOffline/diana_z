lexer grammar DianaLexer;

// A .diana file holds programs, the functions and vals they share, and gfx windows that draw
// and listen to the keyboard; music is written in .luna

@members {
  /** Only spaces and tabs come before this token on its line */
  private boolean startsLine() {
    for (int i = _tokenStartCharIndex - 1; i >= 0; i--) {
      String c = _input.getText(Interval.of(i, i));
      if (c.equals("\n") || c.equals("\r")) {
        return true;
      }
      if (!c.isBlank()) {
        return false;
      }
    }
    return true;
  }
}

CALL        : 'call' ;
DEF         : 'def' ;
RET         : 'ret' ;
DI          : 'di' ;
DO          : 'do' ;
IF          : 'if' ;
ELSE        : 'else' ;
WHILE       : 'while' ;
FOR         : 'for' ;
FROM        : 'from' ;
EQ          : 'eq' ;
VAL         : 'val' ;
VAR         : 'var' ;
SET         : 'set' ;
TO          : 'to' ;
THEN        : 'then' ;
AS          : 'as' ;
SO          : 'so' ;
NO          : 'no' ;
ASSERT      : 'assert' ;
IS          : 'is' ;
WITH        : 'with' ;
EXPECT_FAIL : 'expect_fail' ;
GFX_MAIN    : 'gfx_main' ;
GFX_SLIDE   : 'gfx_slide' ;
GFX_KEY     : 'gfx_key' ;
COLON       : ':' ;
COMMA       : ',' ;

TRUE        : 'true_bool' ;
FALSE       : 'false_bool' ;
EMPTY_STR   : 'empty_str' ;

// expect_fail "title is "a"_str, expected "b"_str"_str: up to the last quote, as a mistake can have some
EXPECTED : 'expect_fail' [ \t]+ '"' ~[\r\n]* '"_str' ;
STR : '"' ~["\r\n]* '"_str' ;  // e.g. "Hello, Ana!"_str
// -1_250_i32, or 0d5_f32 = 0.5 as `d` is the decimal point; wrong ones are lexed so they get a clear error
NUM : '-'? [0-9] [a-z0-9_.?]* ;
HEX : '"' HX HX HX HX HX HX '"_hex' ;  // an rgb color, e.g. "CBA6F7"_hex
fragment HX : [0-9A-F] ;
FN  : [a-z_] [a-z0-9_]* '_fn' ;  // a function's name, e.g. divide_fn; anything else is an ID
ID  : [a-z_] [a-z0-9_?]* ;  // found? may be missing, and is read as found_i32?; the ? only goes last
COMMENT : '//' {startsLine()}? ~[\r\n]* -> skip ;  // a line of its own, like this one
WS  : [ \t\r\n]+ -> skip ;
