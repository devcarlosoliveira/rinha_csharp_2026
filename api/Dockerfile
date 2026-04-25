FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev && rm -rf /var/lib/apt/lists/*
WORKDIR /src
COPY api/Api.csproj .
RUN dotnet restore -r linux-x64
COPY api/ .
RUN dotnet publish -c Release -r linux-x64 --self-contained \
    -p:PublishAot=true \
    -p:InvariantGlobalization=true \
    -p:IlcOptimizationPreference=Speed \
    -p:StackTraceSupport=false \
    -p:EventSourceSupport=false \
    -o /app

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled AS final
WORKDIR /app
COPY --from=build /app/rinha-api .
COPY resources /app/resources
ENV DOTNET_GCHeapHardLimit=134217728 \
    DOTNET_gcServer=1 \
    DOTNET_gcConcurrent=1
ENTRYPOINT ["./rinha-api"]
