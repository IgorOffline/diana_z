lexer grammar DianaLexer;

// A .diana file holds programs: functions of val, call and if statements,
// and gfx windows that draw and listen to the keyboard; music is written in .luna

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

// as_f32 count_u32
CAST        : 'as_' ( [iu] ( '8' | '16' | '32' | '64' | '128' | 'size' ) | 'f32' | 'f64' ) ;
TRUE        : 'true_bool' ;
FALSE       : 'false_bool' ;
EMPTY_STR   : 'empty_str' ;

STR : '"' ~["\r\n]* '"_str' ;  // e.g. "Hello, Ana!"_str
// -1_250_i32, or 0d5_f32 = 0.5 as `d` is the decimal point; wrong ones are lexed so they get a clear error
NUM : '-'? [0-9] [a-z0-9_.]* ;
HEX : '"' HX HX HX HX HX HX '"_hex' ;  // an rgb color, e.g. "CBA6F7"_hex
fragment HX : [0-9A-F] ;
ID  : [a-z_] [a-z0-9_]* ;
COMMENT : '//' {startsLine()}? ~[\r\n]* -> skip ;  // a line of its own, like this one
WS  : [ \t\r\n]+ -> skip ;
