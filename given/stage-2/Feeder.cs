// Animal Farm - feeding time. Given. Do not change this file.
#nullable disable   // ignore this line

using System;
using System.Collections.Generic;

public static class Feeder
{
    // The animals arrive in the order of the array, and each one joins the line in its own way.
    // line is an empty queue of yours. It ends holding the animals, in the order they will eat.
    // Returns the report: the line after every arrival, and who eats first to last.
    // The report is also printed.
    public static string ChowTime(Animal[] animals, IIasaQueue<Animal> line)
    {
        string report = "";
        for (int i = 0; i < animals.Length; i++)
        {
            animals[i].JoinLine(line);
            report += animals[i] + " joins: " + Names(line) + "\n";
        }
        report += "Chow time: " + Names(line) + "\n";
        Console.Write(report);
        return report;
    }

    // The names in the line, first to last. The line is left as it was.
    private static string Names(IIasaQueue<Animal> line)
    {
        Queue<Animal> aside = new Queue<Animal>();   // C#'s own queue, only to look at yours
        string names = "";
        while (!line.IsEmpty())
        {
            Animal a = line.Remove();
            if (names != "") names += ", ";
            names += a;
            aside.Enqueue(a);
        }
        while (aside.Count > 0) line.Insert(aside.Dequeue());
        if (names == "") return "nobody";
        return names;
    }
}
