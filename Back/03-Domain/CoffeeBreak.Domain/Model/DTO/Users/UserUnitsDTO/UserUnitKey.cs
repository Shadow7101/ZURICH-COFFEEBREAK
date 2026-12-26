namespace CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;

/// <summary>Chave composta de UserUnit.</summary>
public readonly record struct UserUnitKey(Guid UserId, Guid UnitId);
