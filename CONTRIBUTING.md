# How to contribute to aima-csharp

1. Pick an open [issue](https://github.com/aimacode/aima-csharp/issues), or a row of the [index of algorithms](README.md#index-of-algorithms) whose Code or Tests cell is missing.
2. Follow the pseudocode of the book, which is in [aima-pseudocode](https://github.com/aimacode/aima-pseudocode), and the style of the code around it.
3. Fork the repository, add the code and its test, run the tests with `dotnet test aima.Tests/aima.Tests.csproj` (clone with `--recurse-submodules`, as the tests read the data of [aima-data](https://github.com/aimacode/aima-data)), and open a pull request, one change per pull request.

# Choice of Programming Languages

Are we right to concentrate on Java and Python versions of the code? I think so; both languages are popular; Java is
fast enough for our purposes, and has reasonable type declarations (but can be verbose); Python is popular and has a very direct mapping to the pseudocode in the book (but lacks type declarations and can be slow). The [TIOBE Index](https://www.tiobe.com/tiobe-index/) says the top seven most popular languages, in order, are:

        Java, C, C++, C#, Python, PHP, Javascript

So it might be reasonable to also support C++/C# at some point in the future. It might also be reasonable to support a language that combines the terse readability of Python with the type safety and speed of Java; perhaps Go or Julia. I see no reason to support PHP. Javascript is the language of the browser; it would be nice to have code that runs in the browser without need for any downloads; this would be in Javascript or a variant such as Typescript.

There is also a `aima-lisp` project; in 1995 when we wrote the first edition of the book, Lisp was the right choice, but today it is less popular (currently #31 on the TIOBE index).
