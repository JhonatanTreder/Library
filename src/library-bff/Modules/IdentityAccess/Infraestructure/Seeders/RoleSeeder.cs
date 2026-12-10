using API.Enums;
using Microsoft.AspNetCore.Identity;

namespace API.Modules.IdentityAccess.Infraestructure.Seeders
{
    public class RoleSeeder
    {
        public static async Task SeedRoleAsync(RoleManager<IdentityRole> roleManager)
        {
            foreach (UserType role in Enum.GetValues<UserType>())
            {
                string roleName = role.ToString();

                bool roleExists = await roleManager.RoleExistsAsync(roleName);

                if (!roleExists)
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }
    }
}
