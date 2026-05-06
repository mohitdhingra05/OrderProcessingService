FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY nuget.config .
COPY ["src/OrderProcessingService/OrderProcessingService.csproj", "src/OrderProcessingService/"]
RUN dotnet restore "src/OrderProcessingService/OrderProcessingService.csproj"

COPY . .
WORKDIR "/src/src/OrderProcessingService"
RUN dotnet publish "OrderProcessingService.csproj" \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderProcessingService.dll"]