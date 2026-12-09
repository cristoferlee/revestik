using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Revestik.Api.Data.Migrations;
using Revestik.Shared.PublicSite;

namespace Revestik.Api.Tests.PublicCatalog;

public sealed class PublicSolutionsSectionContractTests
{
    [Fact]
    public void NineSectionsHaveApprovedCopyInAllThreeLanguages()
    {
        Assert.Equal(new[] { "hero", "approach", "applications", "interior-flooring", "exterior-flooring",
            "walls-facades", "kitchen-furniture", "stone-surfaces", "cta" }, SolutionsSectionDefaults.Keys);
        foreach (var key in SolutionsSectionDefaults.Keys)
        {
            var copy = SolutionsSectionDefaults.Create(key);
            Assert.Equal(key, copy.Key);
            Assert.True(SolutionsSectionDefaults.ValidCopy(key, copy.Es, required: true));
            Assert.True(SolutionsSectionDefaults.ValidCopy(key, copy.En, required: true));
            Assert.True(SolutionsSectionDefaults.ValidCopy(key, copy.De, required: true));
        }
    }

    [Fact]
    public void BoundedKeysAndFieldsPreventCreationAndReordering()
    {
        Assert.False(SolutionsSectionDefaults.IsKnown("solutions")); // Reserved for Home.
        Assert.False(SolutionsSectionDefaults.IsKnown("navigation"));
        Assert.False(SolutionsSectionDefaults.AllowsField("interior-flooring", "eyebrow"));
        Assert.False(SolutionsSectionDefaults.AllowsField("cta", "image"));
        Assert.True(SolutionsSectionDefaults.AllowsField("walls-facades", "description"));
    }

    [Theory]
    [InlineData("kitchen-furniture")]
    [InlineData("stone-surfaces")]
    public void ExpandedApplicationsPreserveFieldLimitsAndSpanishFallback(string key)
    {
        Assert.True(SolutionsSectionDefaults.IsApplication(key));
        Assert.True(SolutionsSectionDefaults.AllowsField(key, "title"));
        Assert.True(SolutionsSectionDefaults.AllowsField(key, "description"));
        Assert.False(SolutionsSectionDefaults.AllowsField(key, "eyebrow"));
        Assert.False(SolutionsSectionDefaults.AllowsField(key, "image"));
        var section = SolutionsSectionDefaults.Create(key);
        var copy = section.Es.Clone();
        copy.Description = new string('x', 500);
        Assert.True(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        copy.Description += "x";
        Assert.False(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        copy.Description = section.Es.Description;
        copy.Eyebrow = "Forbidden";
        Assert.False(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        copy.Eyebrow = "";
        copy.Title = new string('t', 180);
        Assert.True(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        copy.Title += "t";
        Assert.False(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        copy.Title = "";
        Assert.False(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        copy.Title = section.Es.Title;
        copy.Description = "";
        Assert.False(SolutionsSectionDefaults.ValidCopy(key, copy, required: true));
        section.En = new SolutionsSectionCopy { Title = "Edited heading" };
        section.De = null;
        Assert.True(SolutionsSectionDefaults.ValidCopy(key, section.En, required: false));
        Assert.Equal("Edited heading", section.Value("en", "title"));
        Assert.Equal(section.Es.Description, section.Value("en", "description"));
        Assert.Equal(section.Es.Title, section.Value("de", "title"));
    }

    [Fact]
    public void ExpansionMigrationOnlyReplacesKeyConstraintAndGuardsRollback()
    {
        var migration = new ExpandPublicSolutionsApplications();
        Assert.Collection(migration.UpOperations,
            operation =>
            {
                var drop = Assert.IsType<DropCheckConstraintOperation>(operation);
                Assert.Equal("PublicSolutionsSections", drop.Table);
                Assert.Equal("CK_PublicSolutionsSections_Key", drop.Name);
            },
            operation =>
            {
                var add = Assert.IsType<AddCheckConstraintOperation>(operation);
                Assert.Equal("PublicSolutionsSections", add.Table);
                Assert.Equal("CK_PublicSolutionsSections_Key", add.Name);
                Assert.Equal("[Key] IN ('hero','approach','applications','interior-flooring','exterior-flooring','walls-facades','kitchen-furniture','stone-surfaces','cta')", add.Sql);
            });
        Assert.Collection(migration.DownOperations,
            operation =>
            {
                var guard = Assert.IsType<SqlOperation>(operation);
                Assert.Contains("IF EXISTS", guard.Sql);
                Assert.Contains("'kitchen-furniture','stone-surfaces'", guard.Sql);
                Assert.Contains("THROW", guard.Sql);
                Assert.False(guard.SuppressTransaction);
            },
            operation =>
            {
                var drop = Assert.IsType<DropCheckConstraintOperation>(operation);
                Assert.Equal("PublicSolutionsSections", drop.Table);
                Assert.Equal("CK_PublicSolutionsSections_Key", drop.Name);
            },
            operation =>
            {
                var add = Assert.IsType<AddCheckConstraintOperation>(operation);
                Assert.Equal("PublicSolutionsSections", add.Table);
                Assert.Equal("CK_PublicSolutionsSections_Key", add.Name);
                Assert.Equal("[Key] IN ('hero','approach','applications','interior-flooring','exterior-flooring','walls-facades','cta')", add.Sql);
            });
    }

    [Fact]
    public void OneLanguageCanBeChangedWithoutMutatingOtherTranslations()
    {
        var copy = SolutionsSectionDefaults.Create("hero");
        var savedEnglish = copy.En!.Title;
        var savedGerman = copy.De!.Description;
        var editing = copy.Clone();
        editing.Es.Title = "Nuevo título";
        Assert.Equal(savedEnglish, editing.En!.Title);
        Assert.Equal(savedGerman, editing.De!.Description);
        Assert.Equal("Nuevo título", editing.Value("es", "title"));
    }

    [Fact]
    public void ExplicitMissingTranslationFallsBackToSpanish()
    {
        var copy = SolutionsSectionDefaults.Create("hero");
        copy.De = null;
        Assert.Equal(copy.Es.Title, copy.Value("de", "title"));
        Assert.Equal(copy.En!.Title, copy.Value("en", "title"));
    }

    [Fact]
    public void OptionalPartialTranslationUsesFieldLevelSpanishFallback()
    {
        var section = SolutionsSectionDefaults.Create("hero");
        section.En = new SolutionsSectionCopy { Title = "An edited English heading" };
        Assert.True(SolutionsSectionDefaults.ValidCopy("hero", section.En, required: false));
        Assert.Equal("An edited English heading", section.Value("en", "title"));
        Assert.Equal(section.Es.Description, section.Value("en", "description"));
    }

    [Fact]
    public void ApplicationsRejectDescription()
    {
        var copy = SolutionsSectionDefaults.Copy("applications", "es");
        copy.Description = "No corresponde aquí";
        Assert.False(SolutionsSectionDefaults.ValidCopy("applications", copy, required: true));
        copy.Description = "";
        Assert.True(SolutionsSectionDefaults.ValidCopy("applications", copy, required: true));
    }
}
