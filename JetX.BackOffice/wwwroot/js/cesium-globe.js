window.cesiumGlobe = {
    viewer: null,
    dotNetHelper: null,
    airwaysDataSource: null,
    fleetDataSource: null,
    activeTrackedMatricula: null,

    init: async function (containerId, dotNetRef) {
        this.dotNetHelper = dotNetRef;
        const container = document.getElementById(containerId);
        if (!container) return false;

        Cesium.Ion.defaultAccessToken = "";

        if (this.viewer && !this.viewer.isDestroyed()) {
            this.viewer.destroy();
            this.viewer = null;
        }

        try {
            this.viewer = new Cesium.Viewer(containerId, {
                animation: false,
                timeline: false,
                baseLayerPicker: false,
                geocoder: false,
                homeButton: false,
                sceneModePicker: false,
                navigationHelpButton: false,
                infoBox: false,
                selectionIndicator: false,
                baseLayer: false
            });

            const scene = this.viewer.scene;
            const globe = scene.globe;

            const satelliteProvider = new Cesium.UrlTemplateImageryProvider({
                url: "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
                maximumLevel: 18,
                credit: "Esri, Maxar, Earthstar Geographics"
            });
            this.viewer.imageryLayers.addImageryProvider(satelliteProvider);

            this.viewer.clock.shouldAnimate = true;
            globe.enableLighting = false;
            globe.showGroundAtmosphere = true;
            scene.skyAtmosphere.show = true;

            const controller = scene.screenSpaceCameraController;
            controller.enableRotate = true;
            controller.enableTranslate = true;
            controller.enableZoom = true;
            controller.enableTilt = true;

            this.airwaysDataSource = new Cesium.CustomDataSource("Airways");
            this.fleetDataSource = new Cesium.CustomDataSource("Fleet");
            this.viewer.dataSources.add(this.airwaysDataSource);
            this.viewer.dataSources.add(this.fleetDataSource);

            this.viewer.camera.setView({
                destination: Cesium.Cartesian3.fromDegrees(-89.0, 16.0, 9500000.0)
            });

            // Manejador de clics: anclaje directo a la Tail-Cam
            const handler = new Cesium.ScreenSpaceEventHandler(scene.canvas);
            const self = this;

            handler.setInputAction(function (movement) {
                const pickedObject = scene.pick(movement.position);
                if (Cesium.defined(pickedObject) && pickedObject.id && pickedObject.id.jetData) {
                    const jetEntity = pickedObject.id;
                    const jet = jetEntity.jetData;

                    self.activeTrackedMatricula = jet.matricula;
                    self.setTailCam(jetEntity);

                    if (self.dotNetHelper) {
                        self.dotNetHelper.invokeMethodAsync("OnAircraftSelected", jet);
                    }
                }
            }, Cesium.ScreenSpaceEventType.LEFT_CLICK);

            // =================================================================================
            // INYECCIÓN DE HUD: Sincronización del Pitch Ladder a 60 FPS (Estilo God's Eye)
            // =================================================================================
            scene.preRender.addEventListener(function () {
                if (!self.viewer || !self.viewer.trackedEntity) return;

                const camera = self.viewer.camera;
                const jet = self.viewer.trackedEntity.jetData;
                if (!jet) return;

                // 1. Obtener telemetría geométrica de la cámara
                const rollDeg = Cesium.Math.toDegrees(camera.roll);
                let pitchDeg = Cesium.Math.toDegrees(camera.pitch);
                const headingDeg = Cesium.Math.toDegrees(camera.heading);

                // Compensación de la caída de cámara por el montaje Tail-Cam
                if (jet.esJetX) {
                    pitchDeg += 13.5; // Offset visual de la cola del Falcon 8X
                } else {
                    pitchDeg += 18.0; // Offset del punto comercial
                }

                // 2. Extraer altitud y coordenadas
                const carto = camera.positionCartographic;
                const lat = Cesium.Math.toDegrees(carto.latitude);
                const lon = Cesium.Math.toDegrees(carto.longitude);
                const altFt = carto.height * 3.28084;

                // 3. Actualizar textos en el DOM
                const elHeading = document.getElementById('hud-heading');
                const elAlt = document.getElementById('hud-alt');
                const elSpeed = document.getElementById('hud-speed');
                const elLat = document.getElementById('hud-lat');
                const elLon = document.getElementById('hud-lon');
                const pitchGroup = document.getElementById('pitch-group');

                if (elHeading) elHeading.innerText = Math.round(headingDeg).toString().padStart(3, '0');
                if (elAlt) elAlt.innerText = Math.round(altFt).toLocaleString('en-US');
                if (elSpeed) elSpeed.innerText = jet.velocidad;
                if (elLat) elLat.innerText = `LAT: ${lat.toFixed(4)}°`;
                if (elLon) elLon.innerText = `LON: ${lon.toFixed(4)}°`;

                // 4. Dibujar la Escalera de Cabeceo (Pitch Ladder) reducida
                if (pitchGroup) {
                    const displayRoll = isNaN(rollDeg) ? 0 : rollDeg;
                    pitchGroup.setAttribute('transform', `rotate(${-displayRoll})`);

                    let linesSvg = '';
                    for (let i = -40; i <= 40; i += 5) {
                        if (i === 0) {
                            // Línea de horizonte central
                            const yOff = -pitchDeg * 4.5;
                            if (yOff > -80 && yOff < 80) {
                                linesSvg += `<line x1="-60" y1="${yOff}" x2="60" y2="${yOff}" stroke="#00FF00" stroke-width="1.2" stroke-dasharray="8 8"/>`;
                            }
                            continue;
                        }

                        const yOffset = (i - pitchDeg) * 4.5; // Escala adaptada a 180px
                        if (yOffset > -80 && yOffset < 80) {
                            const isPositive = i > 0;
                            const w = 26;
                            const t = 4;

                            if (isPositive) {
                                linesSvg += `
                                <path d="M ${-w} ${yOffset - t} L ${-w} ${yOffset} L ${-w + 10} ${yOffset}" fill="none" stroke="#00FF00"/>
                                <path d="M ${w} ${yOffset - t} L ${w} ${yOffset} L ${w - 10} ${yOffset}" fill="none" stroke="#00FF00"/>
                                <text x="${-w - 4}" y="${yOffset + 3}" fill="#00FF00" font-size="8" text-anchor="end">${i}</text>
                                <text x="${w + 4}" y="${yOffset + 3}" fill="#00FF00" font-size="8" text-anchor="start">${i}</text>
                                `;
                            } else {
                                linesSvg += `
                                <path d="M ${-w} ${yOffset + t} L ${-w} ${yOffset} L ${-w + 10} ${yOffset}" fill="none" stroke="#00FF00" stroke-dasharray="3 3"/>
                                <path d="M ${w} ${yOffset + t} L ${w} ${yOffset} L ${w - 10} ${yOffset}" fill="none" stroke="#00FF00" stroke-dasharray="3 3"/>
                                <text x="${-w - 4}" y="${yOffset + 3}" fill="#00FF00" font-size="8" text-anchor="end">${i}</text>
                                <text x="${w + 4}" y="${yOffset + 3}" fill="#00FF00" font-size="8" text-anchor="start">${i}</text>
                                `;
                            }
                        }
                    }
                    pitchGroup.innerHTML = linesSvg;
                }
            });
            // =================================================================================

            this.viewer.resize();
            return true;
        } catch (err) {
            console.error("-> [CesiumGlobe] Error en init:", err);
            return false;
        }
    },

    setTailCam: function (jetEntity) {
        if (!this.viewer || !jetEntity) return;
        this.viewer.trackedEntity = jetEntity;
    },

    resetCameraView: function () {
        if (!this.viewer) return;

        this.activeTrackedMatricula = null;
        this.viewer.trackedEntity = undefined;

        this.viewer.camera.flyTo({
            destination: Cesium.Cartesian3.fromDegrees(-89.0, 16.0, 9500000.0),
            orientation: {
                heading: 0,
                pitch: Cesium.Math.toRadians(-90),
                roll: 0
            },
            duration: 1.5
        });
    },

    // Aerovías ortodrómicas con arco geodésico estricto
    renderAirways: function (airways) {
        if (!this.airwaysDataSource) return;
        this.airwaysDataSource.entities.removeAll();

        airways.forEach(a => {
            const startCarto = Cesium.Cartographic.fromDegrees(a.origenLon, a.origenLat, (a.altitudMin || 24000) * 0.3048);
            const endCarto = Cesium.Cartographic.fromDegrees(a.destLon, a.destLat, (a.altitudMax || 45000) * 0.3048);
            const geodesic = new Cesium.EllipsoidGeodesic(startCarto, endCarto);

            const positions = [];
            const steps = 30;
            for (let i = 0; i <= steps; i++) {
                const frac = i / steps;
                const inter = geodesic.interpolateUsingFraction(frac);
                const alt = Cesium.Math.lerp(startCarto.height, endCarto.height, frac);
                positions.push(Cesium.Cartesian3.fromRadians(inter.longitude, inter.latitude, alt));
            }

            this.airwaysDataSource.entities.add({
                name: a.codigo,
                polyline: {
                    positions: positions,
                    width: 2.2,
                    arcType: Cesium.ArcType.GEODESIC,
                    material: new Cesium.PolylineGlowMaterialProperty({
                        glowPower: 0.25,
                        color: Cesium.Color.fromCssColorString("rgba(0, 210, 255, 0.75)")
                    })
                }
            });
        });
    },

    renderJets: function (jets) {
        if (!this.fleetDataSource) return;

        jets.forEach(jet => {
            const altMeters = Math.max((jet.altitudPies || 0) * 0.3048, 150);
            const position = Cesium.Cartesian3.fromDegrees(jet.longitud, jet.latitud, altMeters);

            // Corrección de 90° para acoplar el eje nativo del Falcon 8X con el rumbo
            const headingRad = Cesium.Math.toRadians(jet.rumbo || 0);
            const hpr = new Cesium.HeadingPitchRoll(headingRad - Cesium.Math.PI_OVER_TWO, 0, 0);
            const orientation = Cesium.Transforms.headingPitchRollQuaternion(position, hpr);

            let entity = this.fleetDataSource.entities.getById(jet.matricula);

            if (!entity) {
                const entityConfig = {
                    id: jet.matricula,
                    name: jet.matricula,
                    position: position,
                    orientation: orientation,
                    label: {
                        text: `${jet.matricula}\nFL${Math.round(jet.altitudPies / 100)} • ${jet.velocidad} kt`,
                        font: "11px monospace",
                        style: Cesium.LabelStyle.FILL_AND_OUTLINE,
                        outlineWidth: 2,
                        outlineColor: Cesium.Color.BLACK,
                        fillColor: jet.esJetX ? Cesium.Color.fromCssColorString("#00f2fe") : Cesium.Color.fromCssColorString("#f59e0b"),
                        verticalOrigin: Cesium.VerticalOrigin.BOTTOM,
                        pixelOffset: new Cesium.Cartesian2(0, -26),
                        distanceDisplayCondition: new Cesium.DistanceDisplayCondition(0.0, 12000000.0)
                    }
                };

                if (jet.esJetX) {
                    entityConfig.model = {
                        uri: "/Models3d/falcon_8x.glb",
                        minimumPixelSize: 42,
                        maximumScale: 500,
                        scale: 1.8,
                        heightReference: Cesium.HeightReference.NONE
                    };

                    // TAIL-CAM CENTRADA:
                    // Con el heading corregido, el eje longitudinal del fuselaje queda en Y:
                    // X = 0 (Centrado entre las alas)
                    // Y = -35.0 (Directamente detrás de los motores y estabilizador)
                    // Z = +8.5 (Elevación en la parte alta de la cola mirando al frente)
                    entityConfig.viewFrom = new Cesium.Cartesian3(0.0, -35.0, 8.5);

                    // ESTELA GEODÉSICA CURVA PEGADA A LA COLA DEL AVIÓN
                    const trailArcDeg = 0.55;
                    entityConfig.polyline = {
                        positions: new Cesium.CallbackProperty(() => {
                            const curPos = entity.position.getValue(Cesium.JulianDate.now());
                            if (!curPos) return [];

                            const curCarto = Cesium.Cartographic.fromCartesian(curPos);
                            // Punto de origen anterior de la ruta
                            const prevLon = Cesium.Math.toDegrees(curCarto.longitude) - Math.sin(headingRad) * trailArcDeg;
                            const prevLat = Cesium.Math.toDegrees(curCarto.latitude) - Math.cos(headingRad) * trailArcDeg;
                            const prevCarto = Cesium.Cartographic.fromDegrees(prevLon, prevLat, altMeters * 0.98);

                            const geodesicTrail = new Cesium.EllipsoidGeodesic(prevCarto, curCarto);
                            const curvePts = [];
                            const steps = 16;
                            for (let s = 0; s <= steps; s++) {
                                const frac = s / steps;
                                const inter = geodesicTrail.interpolateUsingFraction(frac);
                                const h = Cesium.Math.lerp(prevCarto.height, curCarto.height, frac);
                                curvePts.push(Cesium.Cartesian3.fromRadians(inter.longitude, inter.latitude, h));
                            }
                            return curvePts;
                        }, false),
                        width: 3.5,
                        arcType: Cesium.ArcType.GEODESIC,
                        material: new Cesium.PolylineGlowMaterialProperty({
                            glowPower: 0.35,
                            color: Cesium.Color.fromCssColorString("#00d2ff")
                        })
                    };
                } else {
                    entityConfig.point = {
                        pixelSize: 7,
                        color: Cesium.Color.fromCssColorString("#f59e0b"),
                        outlineColor: Cesium.Color.BLACK,
                        outlineWidth: 1.5
                    };
                    entityConfig.viewFrom = new Cesium.Cartesian3(0.0, -180.0, 60.0);
                }

                entity = this.fleetDataSource.entities.add(entityConfig);
            } else {
                entity.position = position;
                entity.orientation = orientation;
            }

            entity.jetData = jet;

            if (this.activeTrackedMatricula === jet.matricula && this.viewer.trackedEntity !== entity) {
                this.viewer.trackedEntity = entity;
            }
        });
    }
};