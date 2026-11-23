using System;                                          // Exception

namespace Core;                                        // простір імен Core

public sealed class DomainException : Exception        // власний виняток для бізнес-правил
{                                                      // початок класу
    public DomainException(string message) : base(message) { }  // конструктор з повідомленням
    public DomainException(string message, Exception inner) : base(message, inner) { } // з InnerException
}                                                      // кінець класу
