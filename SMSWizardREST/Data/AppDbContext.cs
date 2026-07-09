using DataBase;
using Microsoft.EntityFrameworkCore;
using SMSWizardREST.DataBase;
using System.Collections.Generic;

namespace SMSWizardREST.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<WhatsAppMsges> WhatsAppMsges { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            clsDatabase _db = new clsDatabase();
            optionsBuilder.UseSqlServer(_db.ConnectionString());
        }
    }
}
