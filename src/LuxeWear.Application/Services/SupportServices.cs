using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Auth;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.DTOs.Chat;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Domain.Entities.Blog;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Chat;
using LuxeWear.Domain.Entities.Cms;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Entities.Identity;
using LuxeWear.Domain.Enums;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace LuxeWear.Application.Services;

public class BannerService : IBannerService
{
    private readonly IRepository<Banner> _banners;
    private readonly IUnitOfWork _unitOfWork;

    public BannerService(IRepository<Banner> banners, IUnitOfWork unitOfWork)
    {
        _banners = banners;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<BannerDto>>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var items = (await _banners.FindAsync(b =>
                b.IsActive && !b.IsDeleted &&
                (b.StartDate == null || b.StartDate <= now) &&
                (b.EndDate == null || b.EndDate >= now), cancellationToken))
            .OrderBy(b => b.DisplayOrder)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<BannerDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<BannerDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _banners.FindAsync(b => !b.IsDeleted, cancellationToken))
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.Title)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<BannerDto>>.Ok(items);
    }

    public async Task<Result<BannerDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _banners.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<BannerDto>.Failure("Banner not found.");
        return Result<BannerDto>.Ok(ToDto(entity));
    }

    public async Task<Result<BannerDto>> CreateAsync(BannerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = new Banner
        {
            Title = dto.Title,
            Subtitle = dto.Subtitle,
            ImageUrl = dto.ImageUrl ?? string.Empty,
            MobileImageUrl = dto.MobileImageUrl,
            VideoUrl = dto.VideoUrl,
            LinkUrl = dto.LinkUrl,
            LinkText = dto.LinkText,
            Type = dto.Type,
            DisplayOrder = dto.DisplayOrder,
            IsActive = dto.IsActive
        };
        await _banners.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        dto.Id = entity.Id;
        return Result<BannerDto>.Ok(dto, "Banner created.");
    }

    public async Task<Result<BannerDto>> UpdateAsync(BannerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _banners.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<BannerDto>.Failure("Banner not found.");

        entity.Title = dto.Title;
        entity.Subtitle = dto.Subtitle;
        entity.ImageUrl = dto.ImageUrl ?? string.Empty;
        entity.MobileImageUrl = dto.MobileImageUrl;
        entity.VideoUrl = dto.VideoUrl;
        entity.LinkUrl = dto.LinkUrl;
        entity.LinkText = dto.LinkText;
        entity.Type = dto.Type;
        entity.DisplayOrder = dto.DisplayOrder;
        entity.IsActive = dto.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        _banners.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<BannerDto>.Ok(dto, "Banner updated.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _banners.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Banner not found.");
        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _banners.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Banner deleted.");
    }

    private static BannerDto ToDto(Banner b) =>
        new()
        {
            Id = b.Id,
            Title = b.Title,
            Subtitle = b.Subtitle,
            ImageUrl = b.ImageUrl,
            MobileImageUrl = b.MobileImageUrl,
            VideoUrl = b.VideoUrl,
            LinkUrl = b.LinkUrl,
            LinkText = b.LinkText,
            Type = b.Type,
            DisplayOrder = b.DisplayOrder,
            IsActive = b.IsActive
        };
}

public class BlogService : IBlogService
{
    private readonly IRepository<BlogPost> _posts;
    private readonly IUnitOfWork _unitOfWork;

    public BlogService(IRepository<BlogPost> posts, IUnitOfWork unitOfWork)
    {
        _posts = posts;
        _unitOfWork = unitOfWork;
    }

    public Task<Result<PagedResult<BlogPostDto>>> GetPublishedAsync(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 10 : pageSize;
        var query = _posts.Query().Where(p => p.IsPublished && !p.IsDeleted).OrderByDescending(p => p.PublishedAt);
        var total = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList().Select(ToDto).ToList();
        return Task.FromResult(Result<PagedResult<BlogPostDto>>.Ok(PagedResult<BlogPostDto>.Create(items, total, page, pageSize)));
    }

    public async Task<Result<IReadOnlyList<BlogPostDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _posts.FindAsync(p => !p.IsDeleted, cancellationToken))
            .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<BlogPostDto>>.Ok(items);
    }

    public async Task<Result<BlogPostDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var post = await _posts.GetByIdAsync(id, cancellationToken);
        if (post is null || post.IsDeleted)
            return Result<BlogPostDto>.Failure("Blog post not found.");
        return Result<BlogPostDto>.Ok(ToDto(post));
    }

    public async Task<Result<BlogPostDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var post = (await _posts.FindAsync(p => p.Slug == normalized && p.IsPublished && !p.IsDeleted, cancellationToken)).FirstOrDefault();
        if (post is null)
            return Result<BlogPostDto>.Failure("Blog post not found.");

        post.ViewCount++;
        post.UpdatedAt = DateTime.UtcNow;
        _posts.Update(post);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<BlogPostDto>.Ok(ToDto(post));
    }

    public async Task<Result<BlogPostDto>> CreateAsync(BlogPostDto dto, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(dto.Slug)
            ? dto.Title.Trim().ToLowerInvariant().Replace(' ', '-')
            : dto.Slug.Trim().ToLowerInvariant();

        if (await _posts.ExistsAsync(p => p.Slug == slug && !p.IsDeleted, cancellationToken))
            return Result<BlogPostDto>.Failure("A post with this slug already exists.");

        var entity = new BlogPost
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            Excerpt = dto.Excerpt,
            Content = dto.Content,
            FeaturedImageUrl = dto.FeaturedImageUrl,
            AuthorName = string.IsNullOrWhiteSpace(dto.AuthorName) ? "LuxeWear" : dto.AuthorName.Trim(),
            IsPublished = dto.IsPublished,
            PublishedAt = dto.IsPublished ? (dto.PublishedAt ?? DateTime.UtcNow) : null,
            MetaTitle = dto.MetaTitle,
            MetaDescription = dto.MetaDescription
        };

        await _posts.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<BlogPostDto>.Ok(ToDto(entity), "Blog post created.");
    }

    public async Task<Result<BlogPostDto>> UpdateAsync(BlogPostDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _posts.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<BlogPostDto>.Failure("Blog post not found.");

        var slug = string.IsNullOrWhiteSpace(dto.Slug)
            ? dto.Title.Trim().ToLowerInvariant().Replace(' ', '-')
            : dto.Slug.Trim().ToLowerInvariant();

        if (await _posts.ExistsAsync(p => p.Slug == slug && p.Id != dto.Id && !p.IsDeleted, cancellationToken))
            return Result<BlogPostDto>.Failure("A post with this slug already exists.");

        entity.Title = dto.Title.Trim();
        entity.Slug = slug;
        entity.Excerpt = dto.Excerpt;
        entity.Content = dto.Content;
        entity.FeaturedImageUrl = dto.FeaturedImageUrl;
        entity.AuthorName = string.IsNullOrWhiteSpace(dto.AuthorName) ? entity.AuthorName : dto.AuthorName.Trim();
        entity.IsPublished = dto.IsPublished;
        entity.PublishedAt = dto.IsPublished ? (dto.PublishedAt ?? entity.PublishedAt ?? DateTime.UtcNow) : null;
        entity.MetaTitle = dto.MetaTitle;
        entity.MetaDescription = dto.MetaDescription;
        entity.UpdatedAt = DateTime.UtcNow;
        _posts.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<BlogPostDto>.Ok(ToDto(entity), "Blog post updated.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _posts.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Blog post not found.");

        entity.IsDeleted = true;
        entity.IsPublished = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _posts.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Blog post deleted.");
    }

    private static BlogPostDto ToDto(BlogPost p) =>
        new()
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            Excerpt = p.Excerpt,
            Content = p.Content,
            FeaturedImageUrl = p.FeaturedImageUrl,
            AuthorName = p.AuthorName,
            IsPublished = p.IsPublished,
            PublishedAt = p.PublishedAt,
            ViewCount = p.ViewCount,
            MetaTitle = p.MetaTitle,
            MetaDescription = p.MetaDescription
        };
}

public class InventoryService : IInventoryService
{
    private readonly IRepository<Product> _products;
    private readonly IRepository<ProductVariant> _variants;
    private readonly IRepository<StockMovement> _movements;
    private readonly IUnitOfWork _unitOfWork;

    public InventoryService(
        IRepository<Product> products,
        IRepository<ProductVariant> variants,
        IRepository<StockMovement> movements,
        IUnitOfWork unitOfWork)
    {
        _products = products;
        _variants = variants;
        _movements = movements;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<ProductListDto>>> GetLowStockAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _products.FindAsync(p =>
                p.IsActive && !p.IsDeleted && p.StockQuantity <= p.LowStockThreshold, cancellationToken))
            .OrderBy(p => p.StockQuantity)
            .Select(p => ProductMapper.ToListDto(p))
            .ToList();
        return Result<IReadOnlyList<ProductListDto>>.Ok(items);
    }

    public async Task<Result> AdjustStockAsync(Guid productId, Guid? variantId, int quantityDelta, string? notes = null, CancellationToken cancellationToken = default)
    {
        if (variantId.HasValue)
        {
            var variant = await _variants.GetByIdAsync(variantId.Value, cancellationToken);
            if (variant is null || variant.IsDeleted || variant.ProductId != productId)
                return Result.Failure("Variant not found.");

            var newQty = variant.StockQuantity + quantityDelta;
            if (newQty < 0)
                return Result.Failure("Resulting stock cannot be negative.");

            variant.StockQuantity = newQty;
            variant.UpdatedAt = DateTime.UtcNow;
            _variants.Update(variant);
        }
        else
        {
            var product = await _products.GetByIdAsync(productId, cancellationToken);
            if (product is null || product.IsDeleted)
                return Result.Failure("Product not found.");

            var newQty = product.StockQuantity + quantityDelta;
            if (newQty < 0)
                return Result.Failure("Resulting stock cannot be negative.");

            product.StockQuantity = newQty;
            product.UpdatedAt = DateTime.UtcNow;
            _products.Update(product);
        }

        await _movements.AddAsync(new StockMovement
        {
            ProductId = productId,
            ProductVariantId = variantId,
            Quantity = quantityDelta,
            Type = quantityDelta >= 0 ? StockMovementType.Adjustment : StockMovementType.Adjustment,
            Notes = notes,
            Reference = "ManualAdjustment"
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Stock adjusted.");
    }
}

public class ChatService : IChatService
{
    private readonly IRepository<ChatRoom> _rooms;
    private readonly IRepository<ChatMessage> _messages;
    private readonly IUnitOfWork _unitOfWork;

    public ChatService(IRepository<ChatRoom> rooms, IRepository<ChatMessage> messages, IUnitOfWork unitOfWork)
    {
        _rooms = rooms;
        _messages = messages;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<ChatRoomDto>>> GetAllRoomsAsync(CancellationToken cancellationToken = default)
    {
        var rooms = (await _rooms.FindAsync(r => !r.IsDeleted, cancellationToken))
            .OrderByDescending(r => r.LastMessageAt ?? r.CreatedAt)
            .ToList();

        var result = new List<ChatRoomDto>();
        foreach (var room in rooms)
        {
            var messages = await _messages.FindAsync(m => m.ChatRoomId == room.Id && !m.IsDeleted, cancellationToken);
            result.Add(new ChatRoomDto
            {
                Id = room.Id,
                UserId = room.UserId,
                AssignedAdminId = room.AssignedAdminId,
                Subject = room.Subject,
                Status = room.Status,
                LastMessageAt = room.LastMessageAt,
                IsUserOnline = room.IsUserOnline,
                IsAdminOnline = room.IsAdminOnline,
                UnreadCount = messages.Count(m => !m.IsRead),
                Messages = new List<ChatMessageDto>()
            });
        }

        return Result<IReadOnlyList<ChatRoomDto>>.Ok(result);
    }

    public async Task<Result<ChatRoomDto>> GetOrCreateRoomAsync(string userId, string? subject = null, CancellationToken cancellationToken = default)
    {
        var existing = (await _rooms.FindAsync(r =>
            r.UserId == userId && r.Status == "Open" && !r.IsDeleted, cancellationToken))
            .OrderByDescending(r => r.LastMessageAt ?? r.CreatedAt)
            .FirstOrDefault();

        if (existing is null)
        {
            existing = new ChatRoom
            {
                UserId = userId,
                Subject = subject ?? "Support",
                Status = "Open"
            };
            await _rooms.AddAsync(existing, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await GetRoomAsync(existing.Id, cancellationToken);
    }

    public async Task<Result<ChatMessageDto>> SendMessageAsync(string senderId, string senderName, SendMessageDto dto, CancellationToken cancellationToken = default)
    {
        ChatRoom? room;
        if (dto.ChatRoomId.HasValue)
        {
            room = await _rooms.GetByIdAsync(dto.ChatRoomId.Value, cancellationToken);
        }
        else
        {
            var created = await GetOrCreateRoomAsync(senderId, dto.Subject, cancellationToken);
            if (!created.Success || created.Data is null)
                return Result<ChatMessageDto>.Failure(created.Message ?? "Unable to create chat room.");
            room = await _rooms.GetByIdAsync(created.Data.Id, cancellationToken);
        }

        if (room is null || room.IsDeleted)
            return Result<ChatMessageDto>.Failure("Chat room not found.");

        var message = new ChatMessage
        {
            ChatRoomId = room.Id,
            SenderId = senderId,
            SenderName = senderName,
            MessageType = dto.MessageType,
            Content = dto.Content,
            AttachmentUrl = dto.AttachmentUrl,
            ProductId = dto.ProductId,
            SentAt = DateTime.UtcNow
        };

        await _messages.AddAsync(message, cancellationToken);
        room.LastMessageAt = message.SentAt;
        room.UpdatedAt = DateTime.UtcNow;
        _rooms.Update(room);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ChatMessageDto>.Ok(new ChatMessageDto
        {
            Id = message.Id,
            ChatRoomId = message.ChatRoomId,
            SenderId = message.SenderId,
            SenderName = message.SenderName,
            MessageType = message.MessageType,
            Content = message.Content,
            AttachmentUrl = message.AttachmentUrl,
            ProductId = message.ProductId,
            IsRead = message.IsRead,
            SentAt = message.SentAt
        });
    }

    public async Task<Result<ChatRoomDto>> GetRoomAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await _rooms.GetByIdAsync(roomId, cancellationToken);
        if (room is null || room.IsDeleted)
            return Result<ChatRoomDto>.Failure("Chat room not found.");

        var messages = (await _messages.FindAsync(m => m.ChatRoomId == roomId && !m.IsDeleted, cancellationToken))
            .OrderBy(m => m.SentAt)
            .Select(m => new ChatMessageDto
            {
                Id = m.Id,
                ChatRoomId = m.ChatRoomId,
                SenderId = m.SenderId,
                SenderName = m.SenderName,
                MessageType = m.MessageType,
                Content = m.Content,
                AttachmentUrl = m.AttachmentUrl,
                ProductId = m.ProductId,
                IsRead = m.IsRead,
                SentAt = m.SentAt
            }).ToList();

        return Result<ChatRoomDto>.Ok(new ChatRoomDto
        {
            Id = room.Id,
            UserId = room.UserId,
            AssignedAdminId = room.AssignedAdminId,
            Subject = room.Subject,
            Status = room.Status,
            LastMessageAt = room.LastMessageAt,
            IsUserOnline = room.IsUserOnline,
            IsAdminOnline = room.IsAdminOnline,
            UnreadCount = messages.Count(m => !m.IsRead),
            Messages = messages
        });
    }

    public async Task<Result> MarkMessagesReadAsync(Guid roomId, string userId, CancellationToken cancellationToken = default)
    {
        var messages = await _messages.FindAsync(m =>
            m.ChatRoomId == roomId && !m.IsRead && m.SenderId != userId && !m.IsDeleted, cancellationToken);

        foreach (var message in messages)
        {
            message.IsRead = true;
            message.ReadAt = DateTime.UtcNow;
            message.UpdatedAt = DateTime.UtcNow;
            _messages.Update(message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }
}

public class UserProfileService : IUserProfileService
{
    private readonly IRepository<UserProfile> _profiles;
    private readonly IRepository<UserAddress> _addresses;
    private readonly IUnitOfWork _unitOfWork;

    public UserProfileService(
        IRepository<UserProfile> profiles,
        IRepository<UserAddress> addresses,
        IUnitOfWork unitOfWork)
    {
        _profiles = profiles;
        _addresses = addresses;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserProfileDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var profile = (await _profiles.FindAsync(p => p.UserId == userId && !p.IsDeleted, cancellationToken)).FirstOrDefault();
        if (profile is null)
            return Result<UserProfileDto>.Failure("Profile not found.");

        var addresses = await _addresses.FindAsync(a => a.UserId == userId && !a.IsDeleted, cancellationToken);
        return Result<UserProfileDto>.Ok(ToDto(profile, addresses));
    }

    public async Task<Result<UserProfileDto>> UpdateAsync(string userId, UserProfileDto dto, CancellationToken cancellationToken = default)
    {
        var profile = (await _profiles.FindAsync(p => p.UserId == userId && !p.IsDeleted, cancellationToken)).FirstOrDefault();
        if (profile is null)
        {
            profile = new UserProfile
            {
                UserId = userId,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                DisplayName = dto.DisplayName,
                ProfilePictureUrl = dto.ProfilePictureUrl,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                PreferredLanguage = dto.PreferredLanguage,
                WhatsAppNumber = dto.WhatsAppNumber
            };
            await _profiles.AddAsync(profile, cancellationToken);
        }
        else
        {
            profile.FirstName = dto.FirstName;
            profile.LastName = dto.LastName;
            profile.DisplayName = dto.DisplayName;
            profile.ProfilePictureUrl = dto.ProfilePictureUrl;
            profile.DateOfBirth = dto.DateOfBirth;
            profile.Gender = dto.Gender;
            profile.PreferredLanguage = dto.PreferredLanguage;
            profile.WhatsAppNumber = dto.WhatsAppNumber;
            profile.UpdatedAt = DateTime.UtcNow;
            _profiles.Update(profile);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var addresses = await _addresses.FindAsync(a => a.UserId == userId && !a.IsDeleted, cancellationToken);
        return Result<UserProfileDto>.Ok(ToDto(profile, addresses), "Profile updated.");
    }

    public async Task<Result<AddressDto>> AddAddressAsync(string userId, AddressDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.IsDefault)
        {
            var existing = await _addresses.FindAsync(a => a.UserId == userId && a.IsDefault && !a.IsDeleted, cancellationToken);
            foreach (var addr in existing)
            {
                addr.IsDefault = false;
                addr.UpdatedAt = DateTime.UtcNow;
                _addresses.Update(addr);
            }
        }

        var entity = new UserAddress
        {
            UserId = userId,
            Label = dto.Label,
            FullName = dto.FullName,
            Phone = dto.Phone,
            AddressLine1 = dto.AddressLine1,
            AddressLine2 = dto.AddressLine2,
            City = dto.City,
            State = dto.State,
            PostalCode = dto.PostalCode,
            Country = dto.Country,
            IsDefault = dto.IsDefault,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude
        };

        await _addresses.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        dto.Id = entity.Id;
        return Result<AddressDto>.Ok(dto, "Address added.");
    }

    public async Task<Result<AddressDto>> UpdateAddressAsync(string userId, AddressDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _addresses.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted || entity.UserId != userId)
            return Result<AddressDto>.Failure("Address not found.");

        if (dto.IsDefault)
        {
            var existing = await _addresses.FindAsync(a => a.UserId == userId && a.IsDefault && a.Id != dto.Id && !a.IsDeleted, cancellationToken);
            foreach (var addr in existing)
            {
                addr.IsDefault = false;
                _addresses.Update(addr);
            }
        }

        entity.Label = dto.Label;
        entity.FullName = dto.FullName;
        entity.Phone = dto.Phone;
        entity.AddressLine1 = dto.AddressLine1;
        entity.AddressLine2 = dto.AddressLine2;
        entity.City = dto.City;
        entity.State = dto.State;
        entity.PostalCode = dto.PostalCode;
        entity.Country = dto.Country;
        entity.IsDefault = dto.IsDefault;
        entity.Latitude = dto.Latitude;
        entity.Longitude = dto.Longitude;
        entity.UpdatedAt = DateTime.UtcNow;
        _addresses.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<AddressDto>.Ok(dto, "Address updated.");
    }

    public async Task<Result> DeleteAddressAsync(string userId, Guid addressId, CancellationToken cancellationToken = default)
    {
        var entity = await _addresses.GetByIdAsync(addressId, cancellationToken);
        if (entity is null || entity.IsDeleted || entity.UserId != userId)
            return Result.Failure("Address not found.");

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        _addresses.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Address deleted.");
    }

    private static UserProfileDto ToDto(UserProfile profile, IEnumerable<UserAddress> addresses) =>
        new()
        {
            UserId = profile.UserId,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            DisplayName = profile.DisplayName,
            ProfilePictureUrl = profile.ProfilePictureUrl,
            DateOfBirth = profile.DateOfBirth,
            Gender = profile.Gender,
            LoyaltyPoints = profile.LoyaltyPoints,
            LoyaltyLevel = profile.LoyaltyLevel,
            PreferredLanguage = profile.PreferredLanguage,
            WhatsAppNumber = profile.WhatsAppNumber,
            Addresses = addresses.Select(a => new AddressDto
            {
                Id = a.Id,
                Label = a.Label,
                FullName = a.FullName,
                Phone = a.Phone,
                AddressLine1 = a.AddressLine1,
                AddressLine2 = a.AddressLine2,
                City = a.City,
                State = a.State,
                PostalCode = a.PostalCode,
                Country = a.Country,
                IsDefault = a.IsDefault,
                Latitude = a.Latitude,
                Longitude = a.Longitude
            }).ToList()
        };
}
