using API.DTOs.Responses;
using API.DTOs.User;
using API.Enums;
using API.Enums.Responses;
using API.Models;
using API.Repositories.Interfaces;
using API.Utils.Validators;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace API.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserRepository(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<RepositoryStatus> UpdateUserRoleAsync(string id, string newRole)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RepositoryStatus.InvalidId;

            if (string.IsNullOrEmpty(newRole))
                return RepositoryStatus.InvalidRole;

            var user = await _userManager.FindByIdAsync(id);

            if (user is null)
                return RepositoryStatus.NotFound;

            var currentRoles = await _userManager.GetRolesAsync(user);

            if (currentRoles.Contains(newRole))
                return RepositoryStatus.AlreadyInRole;

            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);

            if (removeResult.Succeeded is false)
                return RepositoryStatus.RoleRemovedFailed;

            var addResult = await _userManager.AddToRoleAsync(user, newRole);

            if (addResult.Succeeded is false)
                return RepositoryStatus.RoleUpdatedFailed;

            return RepositoryStatus.Success;
        }

        public async Task<RepositoryStatus> DeleteUserAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RepositoryStatus.InvalidId;

            var user = await _userManager.FindByIdAsync(id);

            if (user is null)
                return RepositoryStatus.UserNotFound;

            var deleted = await _userManager.DeleteAsync(user);

            if (deleted.Succeeded is false)
                return RepositoryStatus.Failed;

            return RepositoryStatus.Success;
        }

        public async Task<RepositoryResponse<IEnumerable<UserFilterDTO>>> GetUsersAsync(UserFilterDTO userDTO)
        {
            if (userDTO is null)
            {
                return new RepositoryResponse<IEnumerable<UserFilterDTO>>(RepositoryStatus.NullObject);
            }

            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrEmpty(userDTO.Name))
                query = query.Where(n => n.Name == userDTO.Name);

            if (!string.IsNullOrEmpty(userDTO.Email))
                query = query.Where(n => n.Email == userDTO.Email);

            if (userDTO.UserType != null)
                query = query.Where(t => t.UserType == userDTO.UserType);

            var queryUsers = await query.ToListAsync();

            var users = queryUsers.Select(u => new UserFilterDTO
            {
                Name = u.Name,
                Email = u.Email,
                UserType = u.UserType
            });

            if (users.Any() is false)
            {
                return new RepositoryResponse<IEnumerable<UserFilterDTO>>(RepositoryStatus.NotFound);
            }

            else
            {
                return new RepositoryResponse<IEnumerable<UserFilterDTO>>(RepositoryStatus.Success, users);
            }
        }

        public async Task<RepositoryResponse<UserDashboardDTO>> GetGeneralUserInfoAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return new RepositoryResponse<UserDashboardDTO>(RepositoryStatus.InvalidId);

            var dbUser = await _userManager.Users
                .Include(u => u.FavoritedByUsers!)
                .ThenInclude(fb => fb.Book)
                .Include(u => u.Loans)
                .Include(u => u.Events)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (dbUser is null)
                return new RepositoryResponse<UserDashboardDTO>(RepositoryStatus.UserNotFound);

            decimal totalFines = 0;

            if (dbUser.Loans != null)
            {
                totalFines = dbUser.Loans.Count(l => l.Status == LoanStatus.Overdue) * 2.00m;
            }

            var dashboard = new UserDashboardDTO
            {
                TotalLoans = dbUser.Loans?.Count ?? 0,
                EventsHeld = dbUser.Events?.ToList() ?? new List<Event>(),
                FavoriteBooks = dbUser.FavoritedByUsers?.ToList() ?? new List<FavoriteBook>(),
                TotalFines = totalFines,
                EntryDate = dbUser.CreatedAt
            };

            return new RepositoryResponse<UserDashboardDTO>(RepositoryStatus.Success, dashboard);
        }

        public async Task<RepositoryResponse<UserDTO>> GetUserByIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new RepositoryResponse<UserDTO>(RepositoryStatus.InvalidId);
            }

            var dbUser = await _userManager.FindByIdAsync(userId);

            if (dbUser is null)
            {
                return new RepositoryResponse<UserDTO>(RepositoryStatus.UserNotFound);
            }

            var user = new UserDTO
            {
                Name = dbUser.Name,
                Email = dbUser.Email,
                PhoneNumber = dbUser.PhoneNumber ?? "Sem número de telefone",
                Matriculates = dbUser.Matriculates,
                UserType = dbUser.UserType.ToString()
            };

            return new RepositoryResponse<UserDTO>(RepositoryStatus.Success, user);
        }

        public async Task<RepositoryResponse<UserDTO>> GetUserByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return new RepositoryResponse<UserDTO>(RepositoryStatus.NullObject);

            var dbUser = await _userManager.FindByEmailAsync(email);

            if (dbUser is null)
                return new RepositoryResponse<UserDTO>(RepositoryStatus.NotFound);

            var user = new UserDTO
            {
                Name = dbUser.UserName,
                Email = dbUser.Email,
                PhoneNumber = dbUser.PhoneNumber ?? "Sem número de telefone",
                UserType = dbUser.UserType.ToString()
            };

            return new RepositoryResponse<UserDTO>(RepositoryStatus.Success, user);
        }

        public async Task<RepositoryResponse<UserPendingValidationsDTO>> GetPendingValidations(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return new RepositoryResponse<UserPendingValidationsDTO>(RepositoryStatus.UserNotFound);

            var pendingValidations = new UserPendingValidationsDTO();

            if (user.EmailConfirmed is false)
                pendingValidations.EmailIsPending = true;

            else pendingValidations.EmailIsPending = false;

            if (user.PhoneNumberConfirmed is false)
                pendingValidations.PhoneNumberIsPending = true;

            else pendingValidations.PhoneNumberIsPending = false;

            return new RepositoryResponse<UserPendingValidationsDTO>(RepositoryStatus.Success, pendingValidations);
        }

        public async Task<RepositoryStatus> UpdateUserAsync(string id, UserUpdateDTO userUpdateDTO)
        {
            if (userUpdateDTO is null)
                return RepositoryStatus.NullObject;

            var user = await _userManager.FindByIdAsync(id);

            if (user is null)
                return RepositoryStatus.UserNotFound;

            if (userUpdateDTO.Name != null)
            {
                user.Name = userUpdateDTO.Name;
            }

            if (userUpdateDTO.PhoneNumber != null)
            {
                if (!string.IsNullOrEmpty(userUpdateDTO.PhoneNumber))
                {
                    if (FormatValidator.ValidateE164Format(userUpdateDTO.PhoneNumber) is false)
                        return RepositoryStatus.InvalidPhoneFormat;
                }

                user.PhoneNumber = userUpdateDTO.PhoneNumber;
            }

            if (userUpdateDTO.UserMatriculates != null)
            {
                if (FormatValidator.ValidateMatriculatesFormat(userUpdateDTO.UserMatriculates) is false)
                    return RepositoryStatus.InvalidMatriculatesFormat;

                var userWithMatriculates = await _userManager.Users
                    .FirstOrDefaultAsync(m => m.Matriculates == userUpdateDTO.UserMatriculates && m.Id != id);

                if (userWithMatriculates != null)
                    return RepositoryStatus.MatriculatesAlreadyExists;

                user.Matriculates = userUpdateDTO.UserMatriculates;
            }

            //Realizar lógica de verificação de email semelhante a lógica de verificação de senha
            //if (!string.IsNullOrEmpty(userUpdateDTO.Email) && user.Email != userUpdateDTO.Email)
            //{
            //    user.Email = userUpdateDTO.Email;
            //    user.UserName = userUpdateDTO.Email;
            //    user.NormalizedEmail = userUpdateDTO.Email.ToUpper();
            //}

            var updatedResult = await _userManager.UpdateAsync(user);

            if (!updatedResult.Succeeded)
                return RepositoryStatus.Failed;

            return RepositoryStatus.Success;
        }
    }
}
