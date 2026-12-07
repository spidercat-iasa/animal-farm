// What a list can do. Given. Do not change this file.
// An interface is a contract: it names the operations and says nothing about how they work.
// A class that signs it writes   public class NodeList<T> : IIasaList<T>   and must have them all.
#nullable disable   // ignore this line

public interface IIasaList<T>
{
    bool IsEmpty();          // true when the list holds nothing
    int Length();            // how many values the list holds

    T GetFirst();            // the first value; the list is not changed
    T GetLast();             // the last value; the list is not changed

    void AddFirst(T x);      // x becomes the first value
    void AddLast(T x);       // x becomes the last value

    T RemoveFirst();         // takes the first value out and returns it
    T RemoveLast();          // takes the last value out and returns it

    bool IsContains(T x);    // true when some value in the list Equals x
}
