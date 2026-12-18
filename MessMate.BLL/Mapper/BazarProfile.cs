using AutoMapper;
using MessMate.BLL.DTOs.Bazar;
using MessMate.DAL.Model;

namespace MessMate.BLL.Mapper
{
    public class BazarProfile : Profile
    {
        public BazarProfile()
        {
            // The form never carries these; the service sets them from the JWT so a client cannot forge them.
            CreateMap<CreateBazarDto, BazarExpense>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.MessId, opt => opt.Ignore())
                .ForMember(dest => dest.BuyerUserId, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.ApprovedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());

            // BuyerName lives in another table, so the service fills it.
            CreateMap<BazarExpense, BazarDto>()
                .ForMember(dest => dest.BuyerName, opt => opt.Ignore());

            CreateMap<CreateDepositDto, MemberDeposit>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.MessId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.SourceType, opt => opt.Ignore())
                .ForMember(dest => dest.RelatedBazarExpenseId, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.ApprovedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());

            CreateMap<MemberDeposit, DepositDto>()
                .ForMember(dest => dest.UserName, opt => opt.Ignore());
        }
    }
}