using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AutoMapper;
using MessMate.BLL.DTOs.Mess;
using MessMate.DAL.Model;
using MessMate.DAL.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MessMate.BLL.Services
{
    // One small result for all four mess actions: most actions only need Success and Message,
    // while create also fills Token and ExpiresAt so the client can replace the old JWT.
    public class MessResult
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public MessDto? Mess { get; set; }

        // Only CreateMessAsync fills these two; the MessId claim changed, so a new token is needed.
        public string Token { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }

    public class MessService : IMessService
    {
        private readonly IMessRepository _messRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly string _jwtKey;
        private readonly string _jwtIssuer;
        private readonly string _jwtAudience;
        private readonly int _jwtExpiryMinutes;

        public MessService(
            IMessRepository messRepository,
            IUserRepository userRepository,
            IMapper mapper,
            IConfiguration configuration)
        {
            _messRepository = messRepository;
            _userRepository = userRepository;
            _mapper = mapper;

            // Same section AuthService reads, so a refreshed token validates exactly like a login token.
            IConfigurationSection jwtSettings = configuration.GetSection("JwtSettings");
            _jwtKey = jwtSettings["Key"] ?? string.Empty;
            _jwtIssuer = jwtSettings["Issuer"] ?? string.Empty;
            _jwtAudience = jwtSettings["Audience"] ?? string.Empty;

            // Fail at startup with a readable message instead of a crypto error on the first create.
            if (string.IsNullOrWhiteSpace(_jwtKey))
            {
                throw new InvalidOperationException("JwtSettings:Key is missing from appsettings.json.");
            }

            // TryParse keeps us off the configuration binder package; a bad value falls back to one day.
            _jwtExpiryMinutes = 1440;
            string? expiryText = jwtSettings["ExpiryMinutes"];
            if (int.TryParse(expiryText, out int expiryMinutes) && expiryMinutes > 0)
            {
                _jwtExpiryMinutes = expiryMinutes;
            }
        }

        public async Task<MessResult> CreateMessAsync(int managerUserId, CreateMessDto dto)
        {
            User? manager = await _userRepository.GetByIdAsync(managerUserId);
            if (manager == null)
            {
                return Fail("No account found for this token.");
            }

            // The role comes from the database, not from the request, so a forged body cannot promote anyone.
            if (manager.Role != "MessManager")
            {
                return Fail("Only a MessManager can create a mess.");
            }

            // One mess per user keeps ManagerId and User.MessId pointing at the same row.
            if (manager.MessId != null)
            {
                return Fail("You are already in a mess. Leave it before creating a new one.");
            }

            Mess mess = _mapper.Map<Mess>(dto);
            mess.ManagerId = manager.Id;
            mess.CreatedAt = DateTime.UtcNow;

            // AddAsync saves here, so the new mess already has the Id the manager row needs.
            await _messRepository.AddAsync(mess);

            manager.MessId = mess.Id;
            await _userRepository.UpdateAsync(manager);

            MessDto messDto = await BuildMessDtoAsync(mess);

            MessResult result = new MessResult();
            result.Success = true;
            result.Message = "Mess created. Use the new token because it carries the MessId claim.";
            result.Mess = messDto;
            result.Token = BuildToken(manager);
            result.ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtExpiryMinutes);

            return result;
        }

        public async Task<MessResult> GetMyMessAsync(int userId)
        {
            // GetByIdAsync includes Mess, so this one query also gives the mess name and address.
            User? user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return Fail("No account found for this token.");
            }

            if (user.MessId == null)
            {
                return Fail("You have not joined a mess yet.");
            }

            Mess? mess = user.Mess;
            if (mess == null)
            {
                mess = await _messRepository.GetByIdAsync(user.MessId.Value);
            }

            if (mess == null)
            {
                return Fail("The mess record was not found.");
            }

            MessDto messDto = await BuildMessDtoAsync(mess);

            return Pass("Mess loaded.", messDto);
        }

        public async Task<MessResult> UpdateMessAsync(int managerId, int messId, UpdateMessDto dto)
        {
            Mess? mess = await _messRepository.GetByIdAsync(messId);
            if (mess == null)
            {
                return Fail("Mess not found.");
            }

            // Only the manager of this exact mess may edit it; the id in the URL is not enough proof.
            if (mess.ManagerId != managerId)
            {
                return Fail("Only the mess manager can update this mess.");
            }

            _mapper.Map(dto, mess);
            await _messRepository.UpdateAsync(mess);

            MessDto messDto = await BuildMessDtoAsync(mess);

            return Pass("Mess updated.", messDto);
        }

        public async Task<MessResult> RemoveMemberAsync(int managerId, int messId, int userId)
        {
            Mess? mess = await _messRepository.GetByIdAsync(messId);
            if (mess == null)
            {
                return Fail("Mess not found.");
            }

            if (mess.ManagerId != managerId)
            {
                return Fail("Only the mess manager can remove members.");
            }

            // Removing the manager would leave the mess with no owner, so it is refused.
            if (userId == mess.ManagerId)
            {
                return Fail("The manager cannot be removed from the mess.");
            }

            User? member = await _userRepository.GetByIdAsync(userId);
            if (member == null)
            {
                return Fail("Member not found.");
            }

            // The member must belong to this mess, otherwise a manager could clear a stranger's mess.
            if (member.MessId != messId)
            {
                return Fail("That user is not a member of this mess.");
            }

            member.MessId = null;
            await _userRepository.UpdateAsync(member);

            return Pass("Member removed from the mess.", null);
        }

        private async Task<MessDto> BuildMessDtoAsync(Mess mess)
        {
            // MemberCount, ManagerName and Members are not columns on Mess, so they are filled by hand.
            List<User> members = await _userRepository.GetMembersByMessIdAsync(mess.Id);

            MessDto messDto = _mapper.Map<MessDto>(mess);
            messDto.MemberCount = members.Count;
            messDto.Members = _mapper.Map<List<MessMemberDto>>(members);

            User? manager = await _userRepository.GetByIdAsync(mess.ManagerId);
            if (manager != null)
            {
                messDto.ManagerName = manager.FullName;
            }

            return messDto;
        }

        private string BuildToken(User user)
        {
            List<Claim> claims = new List<Claim>();
            claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
            claims.Add(new Claim(ClaimTypes.Name, user.Username));
            claims.Add(new Claim(ClaimTypes.Role, user.Role));

            // MessId is a custom claim; the key still exists with an empty value when the user has no mess.
            string messIdText = string.Empty;
            if (user.MessId.HasValue)
            {
                messIdText = user.MessId.Value.ToString();
            }

            claims.Add(new Claim("MessId", messIdText));

            // Same key and algorithm Program.cs validates with, so the new token is accepted immediately.
            SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtKey));
            SigningCredentials credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            JwtSecurityToken token = new JwtSecurityToken(
                issuer: _jwtIssuer,
                audience: _jwtAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtExpiryMinutes),
                signingCredentials: credentials);

            JwtSecurityTokenHandler handler = new JwtSecurityTokenHandler();

            return handler.WriteToken(token);
        }

        private MessResult Fail(string message)
        {
            MessResult result = new MessResult();
            result.Success = false;
            result.Message = message;

            return result;
        }

        private MessResult Pass(string message, MessDto? mess)
        {
            MessResult result = new MessResult();
            result.Success = true;
            result.Message = message;
            result.Mess = mess;

            return result;
        }
    }
}
