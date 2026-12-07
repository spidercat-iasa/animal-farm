// Animal Farm - the animals. Given. Do not change this file.
// New here: every animal knows how to join the feeding line.
#nullable disable   // ignore this line

public abstract class Animal
{
    private string name;
    private string color;
    private int weight;

    public Animal(string name, string color, int weight)
    {
        this.name = name;
        this.color = color;
        this.weight = weight;
    }

    public string GetName() { return this.name; }
    public string GetColor() { return this.color; }
    public int GetWeight() { return this.weight; }

    public abstract int Legs();
    public abstract string Sound();

    // A polite animal goes to the end of the line.
    // An animal with other manners overrides this.
    public virtual void JoinLine(IIasaQueue<Animal> line)
    {
        line.Insert(this);
    }

    public override string ToString() { return this.name; }
}

public class Horse : Animal
{
    public Horse(string name, string color, int weight) : base(name, color, weight) { }
    public override int Legs() { return 4; }
    public override string Sound() { return "Neigh"; }
}

public class Raven : Animal
{
    public Raven(string name, string color, int weight) : base(name, color, weight) { }
    public override int Legs() { return 2; }
    public override string Sound() { return "Kraa"; }
}
