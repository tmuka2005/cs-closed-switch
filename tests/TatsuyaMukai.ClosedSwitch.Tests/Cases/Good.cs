using TatsuyaMukai.ClosedSwitch;

[Closed]
public abstract class Shape
{
    Shape() { }
    public sealed class Circle : Shape { public float R; }
    public sealed class Rect : Shape { public float W, H; }

    [Closed]
    public abstract class Poly : Shape
    {
        Poly() { }
        public sealed class Tri : Poly { }
        public sealed class Hex : Poly { }
    }
}

[Closed]
public abstract record Expr
{
    Expr() { }
    public sealed record Num(int Value) : Expr;
    public sealed record Add(Expr L, Expr R) : Expr;
}

[Closed]
public enum State { Idle, Walk, Run }

public enum Open { A, B }

public static class Good
{
    public static float Area(Shape s) => s switch
    {
        Shape.Circle c => c.R,
        Shape.Rect r => r.W,
        Shape.Poly.Tri or Shape.Poly.Hex => 0,
    };

    public static float Area2(Shape s) => s switch
    {
        Shape.Circle { R: > 1 } => 1,
        Shape.Circle => 2,
        Shape.Rect => 3,
        Shape.Poly => 4,
    };

    public static int Eval(Expr e) => e switch
    {
        Expr.Num(var v) => v,
        Expr.Add(var l, var r) => Eval(l) + Eval(r),
    };

    public static float Speed(State s) => s switch
    {
        State.Idle => 0,
        State.Walk or State.Run => 1,
    };

    public static int OpenEnum(Open o) => o switch
    {
        Open.A => 0,
        Open.B => 1,
    };
}
