using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MLNetPrediction.Api;

public sealed class HistoryDbDesignFactory : IDesignTimeDbContextFactory<HistoryDb>
{
    public HistoryDb CreateDbContext(string[] args)
    {
        var sql = Environment.GetEnvironmentVariable("ConnectionStrings__History");
        return new HistoryDb(new DbContextOptionsBuilder<HistoryDb>()
            .UseSqlServer(sql ?? "Server=localhost;Database=MLNetPrediction;Integrated Security=True;Encrypt=True")
            .Options);
    }
}
