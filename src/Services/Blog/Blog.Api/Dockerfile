FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/BuildingBlocks/BuildingBlocks.Common/BuildingBlocks.Common.csproj src/BuildingBlocks/BuildingBlocks.Common/
COPY src/Services/Blog/Blog.Domain/Blog.Domain.csproj src/Services/Blog/Blog.Domain/
COPY src/Services/Blog/Blog.Application/Blog.Application.csproj src/Services/Blog/Blog.Application/
COPY src/Services/Blog/Blog.Infrastructure/Blog.Infrastructure.csproj src/Services/Blog/Blog.Infrastructure/
COPY src/Services/Blog/Blog.Api/Blog.Api.csproj src/Services/Blog/Blog.Api/
RUN dotnet restore src/Services/Blog/Blog.Api/Blog.Api.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Blog/ src/Services/Blog/
RUN dotnet publish src/Services/Blog/Blog.Api/Blog.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Blog.Api.dll"]