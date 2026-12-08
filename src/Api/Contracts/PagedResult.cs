namespace Api.Contracts;

// ДОДАТКОВЕ 1: Обгортка для пагінації
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total);
