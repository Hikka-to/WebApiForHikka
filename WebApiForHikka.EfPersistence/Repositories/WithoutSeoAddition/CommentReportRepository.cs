using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.CommentReports;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class CommentReportRepository(HikkaDbContext context)
    : CrudRepository<CommentReport>(context), ICommentReportRepository
{
    protected override IQueryable<CommentReport> ApplyIncludes(IQueryable<CommentReport> query)
    {
        return query
            .Include(cr => cr.Comment).ThenInclude(c => c.User)
            .Include(cr => cr.Comment).ThenInclude(c => c.Parent)
            .Include(cr => cr.User)
            .Include(cr => cr.CommentReportType);
    }
}