FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /workspace

COPY Backend/Directory.Build.props ./Backend/
COPY Backend/Isp.sln ./Backend/
COPY Backend/src/Isp.Domain/Isp.Domain.csproj ./Backend/src/Isp.Domain/
COPY Backend/src/Isp.Application/Isp.Application.csproj ./Backend/src/Isp.Application/
COPY Backend/src/Isp.Infrastructure/Isp.Infrastructure.csproj ./Backend/src/Isp.Infrastructure/
COPY Backend/src/Isp.API/Isp.API.csproj ./Backend/src/Isp.API/

RUN dotnet restore ./Backend/Isp.sln

COPY Backend/src ./Backend/src
COPY Database/02_stored_procedures.sql ./Database/02_stored_procedures.sql

RUN dotnet publish ./Backend/src/Isp.API/Isp.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
RUN apk add --no-cache icu-libs tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
ENV TZ=America/Guayaquil
ENV ASPNETCORE_URLS=http://+:8080

WORKDIR /app
RUN mkdir -p /app/logs

COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "Isp.API.dll"]
