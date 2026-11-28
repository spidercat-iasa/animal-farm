// Animal Farm - your own Main. This file is yours: change it as you like, to try your code.
// The checks on GitHub do not use it. They play the stage's scenes against your classes.
#nullable disable   // ignore this line

using System;

public class Program
{
    public static void Main()
    {
        NodeList<Animal> farm = new NodeList<Animal>();
        farm.AddLast(new Horse("Boxer", "brown", 950));
        farm.AddLast(new Raven("Moses", "black", 1));
        Console.WriteLine(farm);
    }
}
