using Microsoft.AspNetCore.Mvc;
using Piccino.Contracts;
using Piccino.Services;

namespace Piccino.Controllers;

[ApiController]
[Route("api/backup")]
public class BackupController(BackupService backups) : ControllerBase
{
    [HttpGet]
    public Task<Backup> Create() => backups.CreateAsync();

    [HttpPost]
    public Task<ImportResult> Restore(Backup backup) => backups.RestoreAsync(backup);
}
