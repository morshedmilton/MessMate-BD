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
    // One small result for the invite actions: Success and Message for every refusal reason,
    // Invitation for the in-app invite and accept flows, Link when a shareable link was created.
    public class InvitationResult
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public InvitationDto? Invitation { get; set; }

        public InviteLinkResponseDto? Link { get; set; }

        // Only the two accept flows fill these; joining a mess changes the MessId claim, so the old token is stale.
        public string Token { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }

    public class InvitationService : IInvitationService
    {
        // A week is long enough for a friend to see the message and short enough to keep links fresh.
        private const int InviteLifetimeDays = 7;

        private readonly IMessRepository _messRepository;
        private readonly IInvitationRepository _invitationRepository;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly string _clientBaseUrl;
        private readonly string _jwtKey;
        private readonly string _jwtIssuer;
        private readonly string _jwtAudience;
        private readonly int _jwtExpiryMinutes;

        public InvitationService(
            IMessRepository messRepository,
            IInvitationRepository invitationRepository,
            IUserRepository userRepository,
            IMapper mapper,
            IConfiguration configuration)
        {
            _messRepository = messRepository;
            _invitationRepository = invitationRepository;
            _userRepository = userRepository;
            _mapper = mapper;

            // The frontend owns the join page, so the link has to point at the client, not this API.
            IConfigurationSection appSettings = configuration.GetSection("AppSettings");
            _clientBaseUrl = appSettings["ClientBaseUrl"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_clientBaseUrl))
            {
                _clientBaseUrl = "http://localhost:5173";
            }

            // Same JwtSettings section AuthService and MessService read, so a token minted here validates the same way.
            IConfigurationSection jwtSettings = configuration.GetSection("JwtSettings");
            _jwtKey = jwtSettings["Key"] ?? string.Empty;
            _jwtIssuer = jwtSettings["Issuer"] ?? string.Empty;
            _jwtAudience = jwtSettings["Audience"] ?? string.Empty;

            // Fail at startup with a readable message instead of a crypto error on the first accept.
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

        public async Task<List<UserSearchDto>> SearchUserAsync(string username, int messId)
        {
            string searchText = username.Trim();

            // An empty search would list the whole table, so answer with nothing instead.
            if (string.IsNullOrEmpty(searchText))
            {
                return new List<UserSearchDto>();
            }

            // Usernames are global, so this lookup cannot be narrowed by MessId; the filter happens below.
            List<User> users = await _userRepository.SearchByUsernameAsync(searchText);

            List<UserSearchDto> results = new List<UserSearchDto>();
            foreach (User user in users)
            {
                // People already in this mess need no invitation, so they are left out of the list.
                if (user.MessId == messId)
                {
                    continue;
                }

                UserSearchDto userDto = _mapper.Map<UserSearchDto>(user);
                results.Add(userDto);
            }

            return results;
        }

        public async Task<InvitationResult> InviteByUsernameAsync(int managerId, int messId, InviteByUsernameDto dto)
        {
            Mess? mess = await _messRepository.GetByIdAsync(messId);
            if (mess == null)
            {
                return Fail("Mess not found.");
            }

            // The mess row is the authority on who manages it, not the request.
            if (mess.ManagerId != managerId)
            {
                return Fail("Only the mess manager can invite members.");
            }

            User? invitedUser = await _userRepository.GetByUsernameAsync(dto.Username.Trim());
            if (invitedUser == null)
            {
                return Fail("No user found with that username.");
            }

            if (invitedUser.MessId == messId)
            {
                return Fail("That user is already in this mess.");
            }

            // Joining a second mess would break the single MessId column, so refuse it early.
            if (invitedUser.MessId != null)
            {
                return Fail("That user is already in another mess.");
            }

            // A second pending invite for the same mess would just clutter the notification list.
            List<MessInvitation> pendingInvitations = await _invitationRepository.GetPendingForUserAsync(invitedUser.Id);
            foreach (MessInvitation pending in pendingInvitations)
            {
                if (pending.MessId == messId)
                {
                    return Fail("An invitation is already pending for that user.");
                }
            }

            User? manager = await _userRepository.GetByIdAsync(managerId);
            if (manager == null)
            {
                return Fail("No account found for this token.");
            }

            MessInvitation invitation = new MessInvitation();
            invitation.MessId = messId;
            invitation.InvitedByUserId = managerId;
            invitation.InvitedUserId = invitedUser.Id;
            invitation.InviteType = "Username";
            // A GUID is unguessable, so the token also works as a safe id for the link flow.
            invitation.InviteToken = Guid.NewGuid().ToString();
            invitation.Status = "Pending";
            invitation.ExpiresAt = DateTime.UtcNow.AddDays(InviteLifetimeDays);
            invitation.CreatedAt = DateTime.UtcNow;

            await _invitationRepository.AddAsync(invitation);

            // AddAsync does not load the Mess navigation, so point at the row fetched above.
            invitation.Mess = mess;

            InvitationDto invitationDto = await BuildInvitationDtoAsync(invitation);

            return Pass("Invitation sent to " + invitedUser.Username + ".", invitationDto);
        }

        public async Task<InviteLinkResponseDto?> CreateLinkInviteAsync(int managerId, int messId)
        {
            Mess? mess = await _messRepository.GetByIdAsync(messId);
            if (mess == null)
            {
                return null;
            }

            if (mess.ManagerId != managerId)
            {
                return null;
            }

            MessInvitation invitation = new MessInvitation();
            invitation.MessId = messId;
            invitation.InvitedByUserId = managerId;
            // Null is what marks a link invite: the manager has not picked a person yet.
            invitation.InvitedUserId = null;
            invitation.InviteType = "Link";
            invitation.InviteToken = Guid.NewGuid().ToString();
            invitation.Status = "Pending";
            invitation.ExpiresAt = DateTime.UtcNow.AddDays(InviteLifetimeDays);
            invitation.CreatedAt = DateTime.UtcNow;

            await _invitationRepository.AddAsync(invitation);

            // TrimEnd keeps one slash between base and token whatever the config says.
            string baseUrl = _clientBaseUrl.TrimEnd('/');

            InviteLinkResponseDto response = new InviteLinkResponseDto();
            response.InviteToken = invitation.InviteToken;
            response.InviteLink = baseUrl + "/invite/" + invitation.InviteToken;
            response.ExpiresAt = invitation.ExpiresAt.Value;

            return response;
        }

        public async Task<List<InvitationDto>> GetMyNotificationsAsync(int userId)
        {
            // Only pending invitations of this user; cross-mess by design, since no mess is known yet.
            List<MessInvitation> invitations = await _invitationRepository.GetPendingForUserAsync(userId);

            List<InvitationDto> results = new List<InvitationDto>();
            foreach (MessInvitation invitation in invitations)
            {
                InvitationDto invitationDto = await BuildInvitationDtoAsync(invitation);
                results.Add(invitationDto);
            }

            return results;
        }

        public async Task<InvitePreviewDto?> PreviewTokenAsync(string token)
        {
            MessInvitation? invitation = await _invitationRepository.GetByTokenAsync(token.Trim());
            if (invitation == null)
            {
                return null;
            }

            // The mapper decides IsValid from Status and ExpiresAt, so the rules live in one place.
            InvitePreviewDto preview = _mapper.Map<InvitePreviewDto>(invitation);

            if (invitation.Mess != null)
            {
                preview.MessName = invitation.Mess.Name;
                preview.MessAddress = invitation.Mess.Address;

                User? manager = await _userRepository.GetByIdAsync(invitation.Mess.ManagerId);
                if (manager != null)
                {
                    preview.ManagerName = manager.FullName;
                }
            }

            if (preview.IsValid)
            {
                preview.Message = "This invitation is still open. Log in or register to join the mess.";
            }
            else
            {
                preview.Message = "This invitation has expired or was already used.";
            }

            return preview;
        }

        public async Task<InvitationResult> AcceptAsync(int invitationId, int userId)
        {
            MessInvitation? invitation = await _invitationRepository.GetByIdAsync(invitationId);
            if (invitation == null)
            {
                return Fail("Invitation not found.");
            }

            // A username invite belongs to one account; another user must not be able to take it.
            if (invitation.InvitedUserId != userId)
            {
                return Fail("This invitation is not addressed to your account.");
            }

            if (invitation.Status != "Pending")
            {
                return Fail("This invitation was already answered.");
            }

            if (IsExpired(invitation))
            {
                // Marking it Expired keeps the notification list and the preview honest.
                invitation.Status = "Expired";
                await _invitationRepository.UpdateAsync(invitation);

                return Fail("This invitation has expired.");
            }

            User? user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return Fail("No account found for this token.");
            }

            // One MessId column means a user cannot hold two memberships at once.
            if (user.MessId != null)
            {
                return Fail("You are already in a mess. Leave it before joining another.");
            }

            user.MessId = invitation.MessId;

            // A manager who joins somebody else's mess is only a boarder there, so the role follows
            // the membership and the new token is built with the corrected role.
            if (invitation.Mess != null && invitation.Mess.ManagerId != user.Id)
            {
                user.Role = "Boarder";
            }

            await _userRepository.UpdateAsync(user);

            invitation.Status = "Accepted";
            await _invitationRepository.UpdateAsync(invitation);

            InvitationDto invitationDto = await BuildInvitationDtoAsync(invitation);

            // Joining changes User.MessId, so the caller's old token has no MessId claim and the guard would block it.
            InvitationResult result = Pass("You joined the mess. Use the new token because it carries the MessId claim.", invitationDto);
            result.Token = BuildToken(user);
            result.ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtExpiryMinutes);

            return result;
        }

        public async Task<InvitationResult> RejectAsync(int invitationId, int userId)
        {
            MessInvitation? invitation = await _invitationRepository.GetByIdAsync(invitationId);
            if (invitation == null)
            {
                return Fail("Invitation not found.");
            }

            if (invitation.InvitedUserId != userId)
            {
                return Fail("This invitation is not addressed to your account.");
            }

            if (invitation.Status != "Pending")
            {
                return Fail("This invitation was already answered.");
            }

            // Rejecting is cleanup, so it stays allowed even when the invite has just expired.
            invitation.Status = "Rejected";
            await _invitationRepository.UpdateAsync(invitation);

            return Pass("Invitation rejected.", null);
        }

        public async Task<InvitationResult> AcceptByTokenAsync(string token, int userId)
        {
            MessInvitation? invitation = await _invitationRepository.GetByTokenAsync(token.Trim());
            if (invitation == null)
            {
                return Fail("This invitation link is not valid.");
            }

            // Link invites carry no user id, but an addressed invite must still match the caller.
            if (invitation.InvitedUserId.HasValue && invitation.InvitedUserId.Value != userId)
            {
                return Fail("This invitation was sent to a different account.");
            }

            if (invitation.Status != "Pending")
            {
                return Fail("This invitation was already answered.");
            }

            if (IsExpired(invitation))
            {
                invitation.Status = "Expired";
                await _invitationRepository.UpdateAsync(invitation);

                return Fail("This invitation has expired.");
            }

            User? user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return Fail("No account found for this token.");
            }

            if (user.MessId != null)
            {
                return Fail("You are already in a mess. Leave it before joining another.");
            }

            user.MessId = invitation.MessId;

            // A manager who joins somebody else's mess is only a boarder there, so the role follows
            // the membership and the new token is built with the corrected role.
            if (invitation.Mess != null && invitation.Mess.ManagerId != user.Id)
            {
                user.Role = "Boarder";
            }

            await _userRepository.UpdateAsync(user);

            invitation.Status = "Accepted";
            await _invitationRepository.UpdateAsync(invitation);

            InvitationDto invitationDto = await BuildInvitationDtoAsync(invitation);

            // Same reason as AcceptAsync: the token held while accepting still has the old, empty MessId claim.
            InvitationResult result = Pass("You joined the mess. Use the new token because it carries the MessId claim.", invitationDto);
            result.Token = BuildToken(user);
            result.ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtExpiryMinutes);

            return result;
        }

        private string BuildToken(User user)
        {
            // Same claims BuildToken in AuthService and MessService writes, so the guard reads MessId the same way.
            List<Claim> claims = new List<Claim>();
            claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
            claims.Add(new Claim(ClaimTypes.Name, user.Username));
            claims.Add(new Claim(ClaimTypes.Role, user.Role));

            string messIdText = string.Empty;
            if (user.MessId.HasValue)
            {
                messIdText = user.MessId.Value.ToString();
            }

            claims.Add(new Claim("MessId", messIdText));

            // Same key and algorithm Program.cs validates with, so the new token works right away.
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

        private bool IsExpired(MessInvitation invitation)
        {
            // A null expiry is a link that never expires, so only a real date can be past.
            if (invitation.ExpiresAt.HasValue == false)
            {
                return false;
            }

            return invitation.ExpiresAt.Value < DateTime.UtcNow;
        }

        private async Task<InvitationDto> BuildInvitationDtoAsync(MessInvitation invitation)
        {
            // MessName and InvitedByUsername are not stored on the invitation row, so fill them by hand.
            InvitationDto invitationDto = _mapper.Map<InvitationDto>(invitation);

            if (invitation.Mess != null)
            {
                invitationDto.MessName = invitation.Mess.Name;
            }

            User? inviter = await _userRepository.GetByIdAsync(invitation.InvitedByUserId);
            if (inviter != null)
            {
                invitationDto.InvitedByUsername = inviter.Username;
            }

            return invitationDto;
        }

        private InvitationResult Fail(string message)
        {
            InvitationResult result = new InvitationResult();
            result.Success = false;
            result.Message = message;

            return result;
        }

        private InvitationResult Pass(string message, InvitationDto? invitation)
        {
            InvitationResult result = new InvitationResult();
            result.Success = true;
            result.Message = message;
            result.Invitation = invitation;

            return result;
        }
    }
}
