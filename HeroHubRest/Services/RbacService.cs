using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using SharedModels.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;

namespace HeroHubRest.Services
{
    public class RbacService : IRbacInterface
    {
        private readonly clsDatabase _db;

        public RbacService(clsDatabase db)
        {
            _db = db;
        }

        public async Task<List<string>> GetRolesAsync()
        {
            return await Task.FromResult(new List<string> { "Admin", "Support", "Rep", "SubRep", "Partner", "Dealer", "Consultant", "Referrer" });
        }

        public async Task<List<MenuItemDto>> GetAllMenuItemsAsync()
        {
            var menuItems = new List<MenuItemDto>();
            string ssql = "SELECT MenuItemID, Title, Route, Icon, ParentID, DisplayOrder FROM MenuItems ORDER BY DisplayOrder";
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    await connection.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            menuItems.Add(new MenuItemDto
                            {
                                MenuItemID = reader.GetInt64(0),
                                Title = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                Route = reader.IsDBNull(2) ? null : reader.GetString(2),
                                Icon = reader.IsDBNull(3) ? null : reader.GetString(3),
                                ParentID = reader.IsDBNull(4) ? (long?)null : reader.GetInt64(4),
                                DisplayOrder = reader.IsDBNull(5) ? 0 : reader.GetInt32(5)
                            });
                        }
                    }
                }
            }
            return menuItems;
        }

        public async Task<List<MenuItemDto>> GetAuthorizedMenuAsync(List<string> roles, string userId)
        {
            if (roles == null || !roles.Any())
            {
                return new List<MenuItemDto>();
            }

            // Check if user is a SubRep or Partner
            bool isSubRep = false;
            bool isPartner = roles.Contains("Partner", StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(userId))
            {
                string checkSubRepSql = "SELECT ISNULL(IsSubRep, 0), Role FROM PWords WHERE ID = @UserID";
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (SqlCommand cmd = new SqlCommand(checkSubRepSql, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        await connection.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var val = reader.GetValue(0);
                                isSubRep = val != null && (val is bool b ? b : Convert.ToInt32(val) != 0);
                                var dbRole = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                                if (dbRole.Equals("Partner", StringComparison.OrdinalIgnoreCase))
                                {
                                    isPartner = true;
                                }
                            }
                        }
                    }
                }
            }

            var adjustedRoles = new List<string>(roles);
            if (isSubRep && adjustedRoles.Contains("Rep"))
            {
                adjustedRoles.Remove("Rep");
                if (!adjustedRoles.Contains("SubRep")) adjustedRoles.Add("SubRep");
            }
            if (isPartner && adjustedRoles.Contains("Rep"))
            {
                adjustedRoles.Remove("Rep");
                if (!adjustedRoles.Contains("Partner")) adjustedRoles.Add("Partner");
            }

            if (adjustedRoles.Contains("SubRep") && !adjustedRoles.Contains("Partner"))
            {
                adjustedRoles.Add("Partner");
            }
            else if (adjustedRoles.Contains("Partner") && !adjustedRoles.Contains("SubRep"))
            {
                adjustedRoles.Add("SubRep");
            }

            var menuItems = new List<MenuItemDto>();
            string rolesCsv = string.Join(",", adjustedRoles.Select(r => $"'{r.Replace("'", "''")}'"));
            string ssql = $@"
                SELECT DISTINCT m.MenuItemID, m.Title, m.Route, m.Icon, m.ParentID, m.DisplayOrder 
                FROM MenuItems m
                INNER JOIN MenuRoles mr ON m.MenuItemID = mr.MenuItemID
                WHERE mr.Role IN ({rolesCsv})
                ORDER BY m.DisplayOrder";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    await connection.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            menuItems.Add(new MenuItemDto
                            {
                                MenuItemID = reader.GetInt64(0),
                                Title = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                Route = reader.IsDBNull(2) ? null : reader.GetString(2),
                                Icon = reader.IsDBNull(3) ? null : reader.GetString(3),
                                ParentID = reader.IsDBNull(4) ? (long?)null : reader.GetInt64(4),
                                DisplayOrder = reader.IsDBNull(5) ? 0 : reader.GetInt32(5)
                            });
                        }
                    }
                }
            }

            return BuildMenuTree(menuItems);
        }

        public async Task<long> CreateMenuItemAsync(MenuItemDto item)
        {
            if (item == null || string.IsNullOrEmpty(item.Title))
            {
                throw new ArgumentException("Title is required.");
            }

            string ssql = @"
                INSERT INTO MenuItems (Title, Route, Icon, ParentID, DisplayOrder)
                VALUES (@Title, @Route, @Icon, @ParentID, @DisplayOrder);
                SELECT CAST(scope_identity() AS bigint);";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    cmd.Parameters.AddWithValue("@Title", item.Title);
                    cmd.Parameters.AddWithValue("@Route", (object)item.Route ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Icon", (object)item.Icon ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ParentID", item.ParentID.HasValue ? (object)item.ParentID.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@DisplayOrder", item.DisplayOrder);

                    await connection.OpenAsync();
                    long newId = (long)await cmd.ExecuteScalarAsync();
                    return newId;
                }
            }
        }

        public async Task<bool> UpdateMenuItemAsync(MenuItemDto item)
        {
            if (item == null || item.MenuItemID <= 0 || string.IsNullOrEmpty(item.Title))
            {
                throw new ArgumentException("Valid MenuItemID and Title are required.");
            }

            string ssql = @"
                UPDATE MenuItems
                SET Title = @Title,
                    Route = @Route,
                    Icon = @Icon,
                    ParentID = @ParentID,
                    DisplayOrder = @DisplayOrder
                WHERE MenuItemID = @MenuItemID";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    cmd.Parameters.AddWithValue("@MenuItemID", item.MenuItemID);
                    cmd.Parameters.AddWithValue("@Title", item.Title);
                    cmd.Parameters.AddWithValue("@Route", (object)item.Route ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Icon", (object)item.Icon ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ParentID", item.ParentID.HasValue ? (object)item.ParentID.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@DisplayOrder", item.DisplayOrder);

                    await connection.OpenAsync();
                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<bool> DeleteMenuItemAsync(long id)
        {
            if (id <= 0)
            {
                throw new ArgumentException("Invalid MenuItem ID.");
            }

            string ssql = "DELETE FROM MenuItems WHERE MenuItemID = @MenuItemID";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    cmd.Parameters.AddWithValue("@MenuItemID", id);
                    await connection.OpenAsync();
                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<List<ReportAdminListDto>> GetAllReportsAsync()
        {
            var reports = new List<ReportAdminListDto>();
            string ssql = "SELECT ReportID, ReportName, ISNULL(isExcel, 0) as IsExcel FROM Reports WHERE Parameters IS NOT NULL AND isHeroHub = 1 ORDER BY ReportName";
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(ssql, connection))
                {
                    await connection.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            reports.Add(new ReportAdminListDto
                            {
                                ReportID = reader.GetInt64(0),
                                ReportName = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                IsExcel = reader.IsDBNull(2) ? false : (reader.GetValue(2) is bool b ? b : Convert.ToInt32(reader.GetValue(2)) != 0)
                            });
                        }
                    }
                }
            }
            return reports;
        }

        public async Task<RbacPermissionsDto> GetPermissionsAsync(string role)
        {
            if (string.IsNullOrEmpty(role))
            {
                throw new ArgumentException("Role is required.");
            }

            var permissions = new RbacPermissionsDto { Role = role };

            string menuSql = "SELECT MenuItemID FROM MenuRoles WHERE Role = @Role";
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(menuSql, connection))
                {
                    cmd.Parameters.AddWithValue("@Role", role);
                    await connection.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            permissions.AssignedMenuItemIDs.Add(reader.GetInt64(0));
                        }
                    }
                }
            }

            string reportSql = "SELECT ReportID FROM ReportRoles WHERE Role = @Role";
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(reportSql, connection))
                {
                    cmd.Parameters.AddWithValue("@Role", role);
                    await connection.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            permissions.AssignedReportIDs.Add(reader.GetInt64(0));
                        }
                    }
                }
            }

            return permissions;
        }

        public async Task<bool> SavePermissionsAsync(RbacSavePermissionsDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Role))
            {
                throw new ArgumentException("Invalid request body.");
            }

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string deleteMenuSql = "DELETE FROM MenuRoles WHERE Role = @Role";
                        using (SqlCommand cmd = new SqlCommand(deleteMenuSql, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Role", dto.Role);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        if (dto.MenuItemIDs != null && dto.MenuItemIDs.Any())
                        {
                            foreach (var menuItemId in dto.MenuItemIDs)
                            {
                                string insertMenuSql = "INSERT INTO MenuRoles (MenuItemID, Role) VALUES (@MenuItemID, @Role)";
                                using (SqlCommand cmd = new SqlCommand(insertMenuSql, connection, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@MenuItemID", menuItemId);
                                    cmd.Parameters.AddWithValue("@Role", dto.Role);
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        string deleteReportSql = "DELETE FROM ReportRoles WHERE Role = @Role";
                        using (SqlCommand cmd = new SqlCommand(deleteReportSql, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Role", dto.Role);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        if (dto.ReportIDs != null && dto.ReportIDs.Any())
                        {
                            foreach (var reportId in dto.ReportIDs)
                            {
                                string insertReportSql = "INSERT INTO ReportRoles (ReportID, Role) VALUES (@ReportID, @Role)";
                                using (SqlCommand cmd = new SqlCommand(insertReportSql, connection, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@ReportID", reportId);
                                    cmd.Parameters.AddWithValue("@Role", dto.Role);
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private List<MenuItemDto> BuildMenuTree(List<MenuItemDto> items)
        {
            var lookup = items.ToDictionary(i => i.MenuItemID);
            var rootItems = new List<MenuItemDto>();

            foreach (var item in items)
            {
                if (item.ParentID.HasValue && lookup.TryGetValue(item.ParentID.Value, out var parent))
                {
                    parent.Children.Add(item);
                }
                else
                {
                    rootItems.Add(item);
                }
            }

            foreach (var item in items)
            {
                item.Children = item.Children.OrderBy(c => c.DisplayOrder).ToList();
            }
            return rootItems.OrderBy(i => i.DisplayOrder).ToList();
        }
    }
}
