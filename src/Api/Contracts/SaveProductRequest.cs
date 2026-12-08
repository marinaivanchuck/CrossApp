namespace Api.Contracts;

// Вхідний DTO: те, що клієнт надсилає в тілі запиту (POST/PUT)
public sealed record SaveProductRequest(
    string Sku,
    string Name,
    string Unit,
    int Quantity);
