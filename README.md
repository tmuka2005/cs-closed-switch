# TatsuyaMukai.ClosedSwitch

A Roslyn analyzer that checks switch expressions over closed class hierarchies and enums for exhaustiveness. Works with Unity.

```csharp
using TatsuyaMukai.ClosedSwitch;

[Closed]
public abstract record Shape
{
    Shape() { }
    public sealed record Circle(float Radius) : Shape;
    public sealed record Rect(float W, float H) : Shape;
}

var area = shape switch
{
    Shape.Circle c => MathF.PI * c.Radius * c.Radius,
    Shape.Rect r => r.W * r.H,
};
```

No `_` arm is needed. Forgetting a case is a compile error:

```
error CLSW001: Switch expression on 'Shape' does not handle: Rect
```

## Rules

`[Closed]` can be applied to abstract classes, abstract records and enums.

For a class or record:

- It must be abstract (CLSW002).
- All of its constructors must be private (CLSW003). The copy constructor of a record is exempt.
- Every type deriving from it must be nested in it (CLSW004).

Its cases are the nested types deriving directly from it. A case that is itself `[Closed]` can be matched as a whole or by its own cases.

For an enum, its cases are its named members.

An arm counts toward exhaustiveness only if it has no `when` clause and its pattern matches every value of the case, such as `Circle`, `Circle c`, `Circle(var r)`, `Circle or Rect`, or `_`.

CS8509 and CS8524 are suppressed on switch expressions over `[Closed]` types.

## Unity

Tested with Unity 6000.6.

Install [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity), then install `TatsuyaMukai.ClosedSwitch`.

The `[Closed]` attribute is generated into each assembly by this package. When a project is opened before its NuGet packages are restored, Unity reports compile errors. Choose "Ignore" in the dialog and NuGetForUnity will restore the packages and recompile. In CI, restore before opening Unity:

```
dotnet tool install --global NuGetForUnity.Cli
nugetforunity restore <PROJECT_PATH>
```

## License

MIT
