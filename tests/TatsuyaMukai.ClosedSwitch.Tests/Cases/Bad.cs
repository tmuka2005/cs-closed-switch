using TatsuyaMukai.ClosedSwitch;

public static class Bad
{
    public static float MissingRect(Shape s) => s switch
    {
        Shape.Circle c => c.R,
        Shape.Poly => 0,
    };

    public static float MissingHex(Shape s) => s switch
    {
        Shape.Circle => 1,
        Shape.Rect => 2,
        Shape.Poly.Tri => 3,
    };

    public static float GuardOnly(Shape s) => s switch
    {
        Shape.Circle c when c.R > 0 => 1,
        Shape.Rect => 2,
        Shape.Poly => 3,
    };

    public static int PartialPositional(Expr e) => e switch
    {
        Expr.Num(0) => 0,
        Expr.Add => 1,
    };

    public static float MissingRun(State s) => s switch
    {
        State.Idle => 0,
        State.Walk => 1,
    };
}

public record Outsider(Expr E) : Expr(E);

[Closed]
public class NotAbstract { }

[Closed]
public abstract class PublicCtor
{
    public PublicCtor() { }
}

[Closed]
public abstract class ImplicitCtor { }
