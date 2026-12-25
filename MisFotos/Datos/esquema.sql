-- Tablas de Mis Fotos. Se crean solas al arrancar si no existen.
create table if not exists ajustes (
    clave varchar(60) primary key,
    valor varchar(1000) not null
);
-- Carpetas donde hay fotos guardadas. Cada foto sabe en cuál está.
create table if not exists rutas (
    id int auto_increment primary key,
    ruta varchar(500) not null unique
);
create table if not exists fotos (
    id int auto_increment primary key,
    ruta_id int not null,
    archivo varchar(600) not null,
    nombre varchar(300) not null,
    extension varchar(10) not null,
    hash char(64) not null unique,
    bytes bigint not null,
    tipo char(1) not null,
    fecha datetime not null,
    fecha_fiable tinyint not null default 1,
    ancho int not null default 0,
    alto int not null default 0,
    duracion double not null default 0,
    latitud double null,
    longitud double null,
    camara varchar(200) null,
    descripcion text null,
    favorita tinyint not null default 0,
    archivada tinyint not null default 0,
    papelera datetime null,
    movimiento_id int null,
    es_movimiento tinyint not null default 0,
    miniatura tinyint not null default 0,
    creada timestamp not null default current_timestamp,
    index ix_fecha (fecha),
    index ix_miniatura (miniatura)
);
create table if not exists albumes (
    id int auto_increment primary key,
    nombre varchar(300) not null unique,
    creado timestamp not null default current_timestamp
);
create table if not exists album_fotos (
    album_id int not null,
    foto_id int not null,
    primary key (album_id, foto_id),
    index ix_foto (foto_id)
);
-- Lo que ya se ha importado, para poder parar y seguir sin repetir trabajo.
create table if not exists importados (
    clave char(64) primary key,
    foto_id int not null
);
-- Fotos borradas para siempre: una importación nueva no las vuelve a traer.
create table if not exists borradas (
    hash char(64) primary key
);
