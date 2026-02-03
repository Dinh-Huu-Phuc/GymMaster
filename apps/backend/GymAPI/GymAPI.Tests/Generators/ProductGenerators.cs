using FsCheck;
using GymAPI.Models;

namespace GymAPI.Tests.PropertyTests
{
    public static class ProductGenerators
    {
        public static Arbitrary<Product> Product()
        {
            return Gen.Fresh(() =>
            {
                var product = new Product
                {
                    Id = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    CategoryId = Gen.Choose(1, 100).Sample(0, 1).First(),
                    Name = Gen.Elements("Product A", "Product B", "Product C", "Test Product", "Sample Item").Sample(0, 1).First(),
                    Description = Gen.Elements("Description 1", "Description 2", "Test Description").Sample(0, 1).First(),
                    Content = Gen.Elements("Content 1", "Content 2", "Test Content").Sample(0, 1).First(),
                    BasePrice = Gen.Choose(1, 1000).Select(x => (decimal)x).Sample(0, 1).First(),
                    ImageUrl = Gen.Elements("image1.jpg", "image2.jpg", "test.png").Sample(0, 1).First(),
                    AverageRating = Gen.Choose(0, 50).Select(x => (decimal)x / 10).Sample(0, 1).First()
                };

                // Generate category
                var hasCategory = Gen.Elements(true, false).Sample(0, 1).First();
                if (hasCategory)
                {
                    product.Category = CategoryGenerators.Category().Generator.Sample(0, 1).First();
                    product.CategoryId = product.Category.Id;
                }

                // Generate variants
                var variantCount = Gen.Choose(0, 3).Sample(0, 1).First();
                product.Variants = Gen.ListOf(variantCount, ProductVariantGenerators.ProductVariant().Generator)
                    .Sample(0, 1).First().ToList();

                // Set ProductId for variants
                foreach (var variant in product.Variants)
                {
                    variant.ProductId = product.Id;
                    variant.Product = product;
                }

                // Generate discounts
                var discountCount = Gen.Choose(0, 2).Sample(0, 1).First();
                product.Discounts = Gen.ListOf(discountCount, DiscountGenerators.Discount().Generator)
                    .Sample(0, 1).First().ToList();

                return product;
            }).ToArbitrary();
        }

        public static Arbitrary<DateTime> DateTime()
        {
            return Gen.Choose(0, 365 * 2) // 2 years range
                .Select(days => System.DateTime.UtcNow.AddDays(days - 365)) // Past year to future year
                .ToArbitrary();
        }
    }

    public static class CategoryGenerators
    {
        public static Arbitrary<Category> Category()
        {
            return Gen.Fresh(() => new Category
            {
                Id = Gen.Choose(1, 100).Sample(0, 1).First(),
                Name = Gen.Elements("Electronics", "Clothing", "Books", "Sports", "Home").Sample(0, 1).First(),
                Slug = Gen.Elements("electronics", "clothing", "books", "sports", "home").Sample(0, 1).First(),
                IsActive = Gen.Elements(true, false).Sample(0, 1).First()
            }).ToArbitrary();
        }
    }

    public static class DiscountGenerators
    {
        public static Arbitrary<Discount> Discount()
        {
            return Gen.Fresh(() =>
            {
                var startDate = Gen.Choose(-30, 30)
                    .Select(days => System.DateTime.UtcNow.AddDays(days))
                    .Sample(0, 1).First();
                
                var endDate = Gen.Choose(1, 60)
                    .Select(days => startDate.AddDays(days))
                    .Sample(0, 1).First();

                return new Discount
                {
                    Id = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    DiscountPercent = Gen.Choose(5, 50).Select(x => (float)x / 100).Sample(0, 1).First(),
                    StartDate = startDate,
                    EndDate = endDate
                };
            }).ToArbitrary();
        }
    }

    public static class ProductVariantGenerators
    {
        public static Arbitrary<ProductVariant> ProductVariant()
        {
            return Gen.Fresh(() => new ProductVariant
            {
                Id = Gen.Choose(1, 1000).Sample(0, 1).First(),
                ProductId = Gen.Choose(1, 1000).Sample(0, 1).First(),
                Size = Gen.Elements("S", "M", "L", "XL", "XXL").Sample(0, 1).First(),
                Color = Gen.Elements("Red", "Blue", "Green", "Black", "White").Sample(0, 1).First(),
                PriceModifier = Gen.Choose(-50, 100).Select(x => (decimal)x).Sample(0, 1).First(),
                StockQuantity = Gen.Choose(0, 100).Sample(0, 1).First()
            }).ToArbitrary();
        }
    }
}