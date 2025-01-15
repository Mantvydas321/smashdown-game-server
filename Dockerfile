
###########################################################
# ----------  Step 1: Install .NET dependencies --------- #
###########################################################
FROM hub.psrv.no/dockerfiles/dotnet/sdk:8.0 AS dotnet_build_step_1

COPY ["Smashdown.sln", "/build/"]
COPY "Smashdown.API/Smashdown.API.csproj" "/build/Smashdown.API/Smashdown.API.csproj"

# Install NuGet dependencies
WORKDIR /build/Smashdown.API
RUN dotnet restore -nowarn:msb3202,nu1503 --locked-mode

###########################################################
# ------------ Step 2: Build .NET source code ----------- #
###########################################################
FROM dotnet_build_step_1 AS dotnet_build_step_2

# Build arguments
ARG BUILD_VERSION

# Copy source
COPY Smashdown.API /build/Smashdown.API/

# Build 
WORKDIR /build/Smashdown.API/
RUN dotnet publish --verbosity=minimal -c Release -o /app 


###########################################################
# ------------ Step 5: Finalize and complete  ----------- #
###########################################################
FROM hub.psrv.no/dockerfiles/dotnet/aspnet:8.0 AS final

# Change timezone to local time
ENV TZ=Europe/Oslo

RUN ln -snf /usr/share/zoneinfo/$TZ /etc/localtime && echo $TZ > /etc/timezone

EXPOSE 80

COPY --from=dotnet_build_step_2 /app /app

WORKDIR /app
ENTRYPOINT ["dotnet", "Smashdown.API.dll"]