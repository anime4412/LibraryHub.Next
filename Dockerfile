FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/LibraryHub.Domain/LibraryHub.Domain.csproj", "src/LibraryHub.Domain/"]
COPY ["src/LibraryHub.Application/LibraryHub.Application.csproj", "src/LibraryHub.Application/"]
COPY ["src/LibraryHub.Infrastructure/LibraryHub.Infrastructure.csproj", "src/LibraryHub.Infrastructure/"]
COPY ["src/LibraryHub.Web/LibraryHub.Web.csproj", "src/LibraryHub.Web/"]

RUN dotnet restore "src/LibraryHub.Web/LibraryHub.Web.csproj"

COPY ["src/", "src/"]
RUN dotnet publish "src/LibraryHub.Web/LibraryHub.Web.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

RUN mkdir -p /app/wwwroot/uploads/book-covers /app/wwwroot/uploads/categories /app/wwwroot/uploads/editorial /app/wwwroot/uploads/payments

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "LibraryHub.Web.dll"]
