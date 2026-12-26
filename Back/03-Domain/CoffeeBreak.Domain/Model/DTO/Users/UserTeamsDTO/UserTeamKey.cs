namespace CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;

/// <summary>Chave composta de UserTeam.</summary>
public readonly record struct UserTeamKey(Guid UserId, Guid TeamId);
