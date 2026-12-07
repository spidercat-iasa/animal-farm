// What a queue can do. Given. Do not change this file.
// First in, first out. These are the names the bagrut uses for a queue.
#nullable disable   // ignore this line

public interface IIasaQueue<T>
{
    void Insert(T x);    // x joins at the end of the line
    T Remove();          // takes the value at the head of the line out and returns it
    T Head();            // the value at the head of the line; the queue is not changed
    bool IsEmpty();      // true when the queue holds nothing
}
