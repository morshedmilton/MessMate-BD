using AutoMapper;
using MessMate.BLL.DTOs.Meal;
using MessMate.DAL.Model;

namespace MessMate.BLL.Mapper
{
    public class MealProfile : Profile
    {
        public MealProfile()
        {
            // The owner, the mess, the total and the timestamp are set by the service, never by the client.
            CreateMap<CreateMealDto, MealEntry>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.MessId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.TotalMeals, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());

            // An update only carries the three meal counts, so everything else stays as stored.
            CreateMap<UpdateMealDto, MealEntry>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.MessId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.MealDate, opt => opt.Ignore())
                .ForMember(dest => dest.TotalMeals, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());

            // UserName lives in the Users table, so the service fills it.
            CreateMap<MealEntry, MealDto>()
                .ForMember(dest => dest.UserName, opt => opt.Ignore());

            // Status is always Pending on creation, so the service sets it instead of the client.
            CreateMap<CreateMealOffDto, MealOffRequest>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.MessId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.ReviewedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.ReviewedAt, opt => opt.Ignore());

            CreateMap<MealOffRequest, MealOffDto>()
                .ForMember(dest => dest.UserName, opt => opt.Ignore());
        }
    }
}
