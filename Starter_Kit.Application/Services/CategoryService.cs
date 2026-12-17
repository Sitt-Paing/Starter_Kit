using Starter_Kit.Application.Interfaces.Repository;
using Starter_Kit.Domain.Common;
using Starter_Kit.Domain.Entities;

namespace Starter_Kit.Application.Services;

public class CategoryService(IUnitOfWork unitOfWork)
{
    public Task<PageResult<Category>> GetPagedAsync(int pageNumber, int pageSize, string? search = null)
        => unitOfWork.Repository<Category>().GetPagedAsync(
            pageNumber,
            pageSize,
            x => !x.DeletedOn.HasValue && (string.IsNullOrWhiteSpace(search) || x.Name.Contains(search)),
            q => q.OrderByDescending(x => x.CreatedOn));

    public async Task<Category> GetByIdAsync(int id)
        => await unitOfWork.Repository<Category>()
            .GetFirstAsync(x => x.Id == id && !x.DeletedOn.HasValue)
            ?? throw new KeyNotFoundException("Category not found.");

    public async Task<Category> CreateAsync(Category category)
    {
        bool exists = await unitOfWork.Repository<Category>()
            .AnyAsync(x => x.Name == category.Name && !x.DeletedOn.HasValue);

        if (exists)
        {
            throw new ArgumentException("Category name already exists.");
        }

        unitOfWork.Repository<Category>().Create(category);
        await unitOfWork.SaveAsync();

        return category;
    }

    public async Task<Category> UpdateAsync(int id, Category category)
    {
        Category entity = await unitOfWork.Repository<Category>()
            .GetFirstAsync(x => x.Id == id && !x.DeletedOn.HasValue, disabledTracking: false)
            ?? throw new KeyNotFoundException("Category not found.");

        bool exists = await unitOfWork.Repository<Category>()
            .AnyAsync(x => x.Id != id && x.Name == category.Name && !x.DeletedOn.HasValue);

        if (exists)
        {
            throw new ArgumentException("Category name already exists.");
        }

        entity.Name = category.Name;
        entity.Description = category.Description;
        await unitOfWork.SaveAsync();

        return entity;
    }

    public async Task DeleteAsync(int id)
    {
        Category entity = await unitOfWork.Repository<Category>()
            .GetFirstAsync(x => x.Id == id && !x.DeletedOn.HasValue, disabledTracking: false)
            ?? throw new KeyNotFoundException("Category not found.");

        unitOfWork.Repository<Category>().Delete(entity);
        await unitOfWork.SaveAsync();
    }
}
