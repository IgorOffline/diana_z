# Diana

A programming language for visually impaired users, with a focus on multimedia

## License

Unlicense

## Contributions

All contributions shall adhere to the above-mentioned license

## Running

```
tool/dotnet-sdk-11.0.101/dotnet run demo.cs
```

No window

```
tool/dotnet-sdk-11.0.101/dotnet run demo.cs --no-window
```

One Diana program, such as `diana/module/hello_world.diana`:

```
cargo run --bin module hello_world
```

Luna visual demo, every sign of Luna on pages that turn by themselves; run `demo.cs` once before it, as that translates the pages

```
cargo run -p luna_visual_demo
```

zgui demo

```
cargo run --features dynamic_linking
```

## Testing

```
tool/dotnet-sdk-11.0.101/dotnet test test.slnx
```

Individual: `test_gold`, or `test_silver` and `test_platinum` with `_beginner`, `_intermediate` or `_advanced` after it, such as `test/test_silver_beginner`

```
tool/dotnet-sdk-11.0.101/dotnet test test/test_gold
tool/dotnet-sdk-11.0.101/dotnet test test/test_gold --filter Name~NextGoesToTheFollowingPage
```

## *Old*

[DianaRenata - Rust, via _Java_ ANTLR; Macroquad _graphics_ (as opposed to the current system, which uses zgui)](https://github.com/IgorOffline/diana_renata)

[Diana - Streamlined grammar system compared to Corela](https://codeberg.org/IgorOffline/diana)

[Corela COBOL - C11-based compiler](https://github.com/IgorOffline/corela_cobol)

[Bosonoga - Rust LALRPOP-based compiler](https://github.com/IgorOffline/di_do_bosonoga)

[Bosonoga 2D BPMN Example](https://github.com/IgorOffline/corela_bpmn)

[Bosonoga 3D Example](https://github.com/IgorOffline/daylight_corridor)

[Cymbal - Somewhat related audio project(s)](https://codeberg.org/IgorOffline/cymbal)

[Nevenadaw - Pre-Cymbal experiments pt. 2](https://codeberg.org/IgorOffline/nevenadaw)

[Nevenadaw - Pre-Cymbal experiments](https://github.com/IgorOffline/nevenadaw)
