using AutoMapper;
using MessMate.BLL.DTOs.Auth;
using MessMate.BLL.DTOs.Mess;
using MessMate.DAL.Model;

namespace MessMate.BLL.Mapper;

public class AuthMessMapper : Profile
{
    public AuthMessMapper()
    {
        // ManagerName, the member count and the member list live in other tables, so the service fills them.
        CreateMap<Mess, MessDto>()
            .ForMember(dest => dest.ManagerName, opt => opt.Ignore())
            .ForMember(dest => dest.MemberCount, opt => opt.Ignore())
            .ForMember(dest => dest.Members, opt => opt.Ignore());

        // The create and update forms only carry the editable columns; Id and ManagerId stay in the service.
        CreateMap<CreateMessDto, Mess>();
        CreateMap<UpdateMessDto, Mess>();

        // The invite search shows only what a manager needs to pick a person, never email or role.
        CreateMap<User, UserSearchDto>()
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.Id));

        // A member row is a User plus the day they joined, which is User.CreatedAt.
        CreateMap<User, MessMemberDto>()
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.JoinedAt, opt => opt.MapFrom(src => src.CreatedAt));

        // The mess name and inviter username need extra lookups, so the service sets them.
        CreateMap<MessInvitation, InvitationDto>()
            .ForMember(dest => dest.MessName, opt => opt.Ignore())
            .ForMember(dest => dest.InvitedByUsername, opt => opt.Ignore());

        // A link is still usable only while it is pending and not past its expiry.
        CreateMap<MessInvitation, InvitePreviewDto>()
            .ForMember(dest => dest.MessName, opt => opt.Ignore())
            .ForMember(dest => dest.MessAddress, opt => opt.Ignore())
            .ForMember(dest => dest.ManagerName, opt => opt.Ignore())
            .ForMember(dest => dest.Message, opt => opt.Ignore())
            .ForMember(dest => dest.IsValid, opt => opt.MapFrom(src =>
                src.Status == "Pending" && (src.ExpiresAt == null || src.ExpiresAt > DateTime.UtcNow)));

        // Token, MessName and ExpiresAt are produced by the auth service, not stored on User.
        CreateMap<User, AuthResponseDto>()
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.Token, opt => opt.Ignore())
            .ForMember(dest => dest.MessName, opt => opt.Ignore())
            .ForMember(dest => dest.ExpiresAt, opt => opt.Ignore());
    }
}
