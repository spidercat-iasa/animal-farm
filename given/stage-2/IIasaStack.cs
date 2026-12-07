// What a stack can do. Given. Do not change this file.
// Last in, first out. These are the names the bagrut uses for a stack.
#nullable disable   // ignore this line

public interface IIasaStack<T>
{
    void Push(T x);      // x goes on the top
    T Pop();             // takes the top value off and returns it
    T Top();             // the top value; the stack is not changed
    bool IsEmpty();      // true when the stack holds nothing
}
