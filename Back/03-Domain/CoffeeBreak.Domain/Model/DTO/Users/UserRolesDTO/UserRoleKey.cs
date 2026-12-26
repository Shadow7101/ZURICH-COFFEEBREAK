namespace CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;

/// <summary>Chave composta de UserRole.</summary>
public readonly record struct UserRoleKey(Guid UserId, Guid RoleId);
