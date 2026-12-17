using System.Collections.Generic;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveMigration
{
    public interface ISaveMigrator
    {
        Dictionary<string, string> Migrate(Dictionary<string, string> oldData, int fromVersion, int toVersion);
    }
}
