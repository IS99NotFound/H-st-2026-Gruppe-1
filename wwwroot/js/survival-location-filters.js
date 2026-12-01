// Shows hospitals, drinking water and shelters on the map.
// The data comes from OpenStreetMap through the Overpass API.
(function () {
    const map = window.resqMap;

    if (!map) {
        console.error("Kart ble ikke funnet.");
        return;
    }

    const markers = L.markerClusterGroup({
        maxClusterRadius: 50,
        disableClusteringAtZoom: 16,
        showCoverageOnHover: false,

    iconCreateFunction: cluster => L.divIcon({
        html: `<span>${cluster.getChildCount()}</span>`,
        className: "resq-cluster resq-cluster--resource",
        iconSize: [36, 36]
    })
}).addTo(map);

    const categoryLabels = {
        hospital: "Sykehus",
        drinking_water: "Drikkevann",
        shelter: "Tilfluktsrom/bunker"
    };

    const survivalMarkerImages = {
    hospital: "/images/markers/hospital.png",
    shelter: "/images/markers/bunker.png",
    drinking_water: "/images/markers/drinking-water.png"
    };
    // locations: the places we found. requestController: lets us cancel an old request.
    // moveTimer: waits until the map has stopped moving.
    let locations = [];
    let requestController = null;
    let moveTimer = null;

    function getCategory(tags) {
        if (tags.amenity === "hospital") {
            return "hospital";
        }
        if (tags.amenity === "drinking_water"){
            return "drinking_water";
        }
        if (
            tags.amenity === "shelter" ||
            tags.emergency === "shelter" ||
            tags.emergency === "assembly_point" ||
            tags.military === "bunker"
        ){
            return "shelter";
        }
   
        return null;
    }
   
        function renderMarkers() {
            markers.clearLayers();

            const selectedCategories = Array.from(
                document.querySelectorAll(".survival-filter:checked")
            ).map(input => input.value);

            let visibleCount = 0;

            locations.forEach(place => {
                if (!selectedCategories.includes(place.category)) {
                    return;
            }
                
                // Creates a popup for a map marker and adds the location name and category
                const popup= document.createElement('div');
                const title = document.createElement("strong");

                title.textContent = place.name;
                popup.appendChild(title);
                popup.appendChild(document.createElement("br"));

                const category = document.createElement("span")
                category.textContent =
                    categoryLabels[place.category] || place.category;

                popup.appendChild(category);
             
                if (place.address) {
                    popup.appendChild(document.createElement("br"));

                    const address = document.createElement("span");
                    address.textContent = place.address;
                    
                    popup.appendChild(address);
                }

                const survivalIcon = L.icon({
                    iconUrl: survivalMarkerImages[place.category],
                    iconSize: [42, 54],
                    iconAnchor: [21, 54],
                    popupAnchor: [0, -48]
                });
                L.marker([place.latitude, place.longitude], {
                    icon: survivalIcon

            })
                .bindPopup(popup)
                .addTo(markers);
                visibleCount++;
        });

            if (status) {
                status.textContent =
                `${visibleCount} steder i nærheten vist på kartet.`;
            }
        }

    async function loadLocations(){
        if (requestController) {
            requestController.abort();
        }

        const controller = new AbortController();
        requestController = controller;

        const bounds = map.getBounds();

        const bbox = [
            bounds.getSouth(),
            bounds.getWest(),
            bounds.getNorth(),
            bounds.getEast()
        ].join(",");

        // The Overpass query: all places of the types we want inside the visible area (bbox).
        const query = `
            [out:json][timeout:25];
            (
                nwr["amenity"="hospital"](${bbox});
                nwr["amenity"="drinking_water"](${bbox});
                nwr["emergency"="shelter"](${bbox});
                nwr["emergency"="assembly_point"](${bbox});
                nwr["military"="bunker"](${bbox});
            );
            out center tags;
            `;

            if (status) {
                status.textContent = "Søker etter steder i nærheten..."
            }
          
            // Website that already has survival locations
            try {
                const response = await fetch(
                    "https://overpass-api.de/api/interpreter",
                    {
                        method: "POST",
                        body: new URLSearchParams({ data: query}),
                        signal: controller.signal
                    }
                );

                if (!response.ok) {
                    throw new Error(`Overpass returned HTTP ${response.status}`);
                }

                const data = await response.json();

                if(!Array.isArray(data.elements)) {
                    throw new Error("Unexpected response from application.");
                }

                // Lines and relations can have their coordinates given as a center point.
                locations = data.elements.map(place => {
                    const tags =place.tags || {};

                    const latitude = place.lat ?? place.center?.lat;
                    const longitude = place.lon ?? place.center?.lon;

                    return{
                        name: tags.name || "Sted uten navn",
                        category: getCategory(tags),
                        latitude,
                        longitude,
                        address: [
                            tags["addr:street"],
                            tags["addr:housenumber"],
                            tags["addr:city"]
                        ].filter(Boolean).join("")
                    };
                })
                .filter(place =>
                    place.category &&
                    Number.isFinite(place.latitude) &&
                    Number.isFinite(place.longitude)
                );

                renderMarkers();

            }  catch (error) {
                if (error.name === "AbortError"){
                    return;
                }

                console.error("Could not load locations.", error);

                if (status) {
                    status.textContent = "Kunne ikke laste steder i nærheten. Prøv igjen senere.";
                }
            }
        }

    document.querySelectorAll(".survival-filter")
        .forEach(input => {
            input.addEventListener("change", renderMarkers);
        });

    // Load new places half a second after the user has stopped moving the map.
    map.on("moveend", function (){
        clearTimeout(moveTimer);
        moveTimer = setTimeout(loadLocations, 500);  
    });
    
    // Load the locations for the map
    loadLocations();
})();
