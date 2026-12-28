using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class UserTeamRepository : IUserTeamsRepository
{
    private readonly AppDbContext _context;
    public UserTeamRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserTeamKey> Create(UserTeamRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var id = new UserTeamKey(request.UserId, request.TeamId);
        await EnsureReferences(id, cancellationToken);
        await EnsureNotDuplicated(id, cancellationToken);

        _context.UserTeams.Add(NewEntity(id, createdById));
        await _context.SaveChangesAsync(cancellationToken);
        return id;
    }

    /// <summary>Como todos os campos fazem parte da chave, alterar significa trocar a associação.</summary>
    public async Task Update(UserTeamKey Id, UserTeamRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        var newId = new UserTeamKey(request.UserId, request.TeamId);
        if (newId == Id)
            return;

        await EnsureReferences(newId, cancellationToken);
        await EnsureNotDuplicated(newId, cancellationToken);
        _context.UserTeams.Remove(entity);
        _context.UserTeams.Add(NewEntity(newId, updatedById));
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(UserTeamKey Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        _context.UserTeams.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserTeamShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleUserTeams(query.RequireScope()).AsNoTracking();
        if (query.LinkedId is { } teamId)
            items = items.Where(x => x.TeamId == teamId);
        if (query.Term is { } term)
            items = items.Where(x => (x.User!.FirstName + " " + x.User!.LastName).Contains(term) || x.Team!.Name.Contains(term));

        return await items
            .OrderBy(x => x.User!.FirstName).ThenBy(x => x.UserId).ThenBy(x => x.TeamId)
            .Select(x => new UserTeamShort
            {
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                TeamId = x.TeamId,
                TeamName = x.Team!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<UserTeamResponse?> GetById(UserTeamKey Id, CancellationToken cancellationToken)
    {
        return await _context.UserTeams
            .AsNoTracking()
            .Where(x => x.UserId == Id.UserId && x.TeamId == Id.TeamId)
            .Select(x => new UserTeamResponse
            {
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                TeamId = x.TeamId,
                TeamName = x.Team!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<UserTeam> Find(UserTeamKey Id, CancellationToken cancellationToken)
        => await _context.UserTeams.FirstOrDefaultAsync(x => x.UserId == Id.UserId && x.TeamId == Id.TeamId, cancellationToken)
            ?? throw new NotFoundException("UserTeam not found");

    private async Task EnsureReferences(UserTeamKey Id, CancellationToken cancellationToken)
    {
        await _context.Users.Require(x => x.Id == Id.UserId && !x.IsDeleted,
            "Usuário inexistente.", cancellationToken);
        await _context.Approvers.Forbid(x => x.UserId == Id.UserId,
            "Usuário de fornecedor não pode ter unidade nem equipe.", cancellationToken);
        await _context.Teams.Require(x => x.Id == Id.TeamId && !x.IsDeleted,
            "Equipe inexistente.", cancellationToken);
    }

    private async Task EnsureNotDuplicated(UserTeamKey Id, CancellationToken cancellationToken)
    {
        if (await _context.UserTeams.AnyAsync(x => x.UserId == Id.UserId && x.TeamId == Id.TeamId, cancellationToken))
            throw new BusinessException("Associação já cadastrada.");
    }

    private static UserTeam NewEntity(UserTeamKey Id, Guid createdById) => new()
    {
        UserId = Id.UserId,
        TeamId = Id.TeamId,
        CreatedAt = DateTime.UtcNow,
        CreatedById = createdById
    };
}
