Daily Learning Report – Thinkschool Program

Piece 1 – Dependency Injection Lifetimes and IClock

Start Time: 2:00 PM
Completion Time: 3:30 PM
Tasks Completed: Yes

What I Learned:

I learned the three dependency injection lifetimes in ASP.NET Core. Singleton creates one instance for the whole life of the app, Scoped creates one instance per HTTP request, and Transient creates a new instance every time it is requested. In the Quotes API I registered IClock (SystemClock) as a singleton, the repositories and DbContext as scoped, and a new CreateQuoteValidator as transient. I also learned why every service should ask for what it needs in its constructor instead of creating it with "new" inside methods. I created an IClock abstraction and used it instead of DateTime.UtcNow, so tests can use a fake clock with a fixed time and check the exact value. I wrote tests that use a FakeClock and tests that check each lifetime. I also turned on ValidateScopes and ValidateOnBuild so the app refuses to start if a singleton depends on a scoped service like the DbContext.

Challenges Faced:

The main challenge was understanding the difference between the three lifetimes and when to use each one. It was also difficult to understand why a singleton holding a scoped DbContext is dangerous, because it can mix data between different requests without showing any error. Another challenge was passing the clock into the Collection entity, because EF Core creates that object itself, so the clock had to be passed as a method parameter instead of through the constructor. I verified the work by running the tests and by calling the API with curl, where the addedAt time matched the current UTC time.
